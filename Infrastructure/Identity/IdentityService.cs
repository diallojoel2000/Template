using Application.Common.Interfaces;
using Application.Common.Mappings;
using Application.Common.Models;
using Application.Users;
using LinqKit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private static readonly ApplicationUser DummyUser = new() { FullName = "" };
    private static readonly string DummyPasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(DummyUser, "dummy-password");

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _userClaimsPrincipalFactory;
    private readonly IAuthorizationService _authorizationService;
    private readonly IDateTime _dateTime;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly JwtDetail _jwt;
    private readonly ILogger<IdentityService> _logger;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityRoleServices _identityRoleServices;
    private readonly IEncryptionService _encryptionService;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        IUserClaimsPrincipalFactory<ApplicationUser> userClaimsPrincipalFactory,
        IAuthorizationService authorizationService, IDateTime dateTime,
        IHttpContextAccessor httpContextAccessor, IOptions<JwtDetail> jwt, ILogger<IdentityService> logger, IApplicationDbContext context, IIdentityRoleServices identityRoleServices, IEncryptionService encryptionService)
    {
        _userManager = userManager;
        _userClaimsPrincipalFactory = userClaimsPrincipalFactory;
        _authorizationService = authorizationService;
        _dateTime = dateTime;
        _httpContextAccessor = httpContextAccessor;
        _jwt = jwt.Value;
        _logger = logger;
        _context = context;
        _identityRoleServices = identityRoleServices;
        _encryptionService = encryptionService;
    }

    public async Task<string?> GetUserNameAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user?.UserName;
    }
    public async Task<ResponseDto<TokenVm>> LoginAsync(string username, string password)
    {
        try
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user == null)
            {
                // Same hashing cost as a real attempt so response time doesn't reveal valid usernames.
                _userManager.PasswordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, password);
                return LoginFailed();
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                return LoginFailed();
            }

            if (!await _userManager.CheckPasswordAsync(user, password))
            {
                await _userManager.AccessFailedAsync(user);
                return LoginFailed();
            }

            await _userManager.ResetAccessFailedCountAsync(user);

            var token = CreateToken(new ClaimsIdentity(await BuildClaimsAsync(user, default)));
            var rawRefreshToken = GenerateRefreshToken();
            user.RefreshToken = HashRefreshToken(rawRefreshToken);
            user.RefreshTokenExpiryTime = _dateTime.Now.AddDays(_jwt.RefreshTokenValidityInDays);
            user.LastLogin = _dateTime.Now;

            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                return LoginFailed();
            }

            SetRefreshTokenCookie(rawRefreshToken, user.RefreshTokenExpiryTime.Value);
            return new ResponseDto<TokenVm> { Result = new TokenVm { Token = token } };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred during login for user {Username}", username);
            return new ResponseDto<TokenVm>
            {
                IsSuccess = false,
                DisplayMessage = "An exception occurred, kindly contact the administrator",
            };
        }
    }

    private static ResponseDto<TokenVm> LoginFailed()
    {
        const string message = "Invalid username or password";
        return new ResponseDto<TokenVm>
        {
            IsSuccess = false,
            DisplayMessage = message,
            ErrorMessage = new List<string> { message }
        };
    }

    private async Task<List<Claim>> BuildClaimsAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var permissionIds = await _context.AppRolePermissions
            .Where(m => m.AppRoleId == user.AppRoleId)
            .Select(m => m.PermissionId)
            .ToListAsync(cancellationToken);
        var permissions = await _identityRoleServices.GetRoles(cancellationToken);

        var claims = permissions
            .Where(p => permissionIds.Contains(p.Id) && !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => new Claim(ClaimTypes.Role, p.Name!))
            .ToList();

        claims.Add(new Claim("Username", user.UserName ?? ""));
        claims.Add(new Claim(JwtRegisteredClaimNames.Sub, user.Id));
        claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""));
        claims.Add(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()));
        claims.Add(new Claim("Fullname", user.FullName));
        claims.Add(new Claim("AppRole", user.AppRoleName ?? ""));
        return claims;
    }

    private void SetRefreshTokenCookie(string rawRefreshToken, DateTime expiresUtc)
    {
        _httpContextAccessor.HttpContext?.Response.Cookies.Append("refreshToken", rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/Authentication",
            Expires = new DateTimeOffset(DateTime.SpecifyKind(expiresUtc, DateTimeKind.Utc))
        });
    }
    public async Task<ResponseDto> RefreshToken(string accessToken, CancellationToken cancellationToken)
    {
        var refreshToken = _httpContextAccessor.HttpContext?.Request?.Cookies["refreshToken"];

        var user = await FindUserFromAccessTokenAsync(accessToken);

        if (user == null
            || !RefreshTokenMatches(user.RefreshToken, refreshToken)
            || user.RefreshTokenExpiryTime == null
            || user.RefreshTokenExpiryTime <= _dateTime.Now
            || await _userManager.IsLockedOutAsync(user))
        {
            return RefreshFailed();
        }

        // Claims are rebuilt so permission changes apply and the old jti/exp/iat aren't carried over.
        var token = CreateToken(new ClaimsIdentity(await BuildClaimsAsync(user, cancellationToken)));
        var newRefreshToken = GenerateRefreshToken();

        user.RefreshToken = HashRefreshToken(newRefreshToken);
        user.RefreshTokenExpiryTime = _dateTime.Now.AddDays(_jwt.RefreshTokenValidityInDays);
        user.LastLogin = _dateTime.Now;

        // A concurrent refresh with the same token fails here on the concurrency stamp.
        var update = await _userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            return RefreshFailed();
        }

        SetRefreshTokenCookie(newRefreshToken, user.RefreshTokenExpiryTime.Value);
        return new ResponseDto { Result = new TokenVm { Token = token } };
    }

    public async Task LogoutAsync(string? accessToken, CancellationToken cancellationToken)
    {
        _httpContextAccessor.HttpContext?.Response.Cookies.Delete("refreshToken", new CookieOptions { Path = "/Authentication" });

        var user = await FindUserFromAccessTokenAsync(accessToken);
        var refreshToken = _httpContextAccessor.HttpContext?.Request?.Cookies["refreshToken"];
        if (user != null && RefreshTokenMatches(user.RefreshToken, refreshToken))
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _userManager.UpdateAsync(user);
        }
    }

    private static ResponseDto RefreshFailed()
    {
        const string message = "Invalid access token or refresh token";
        return new ResponseDto
        {
            IsSuccess = false,
            DisplayMessage = message,
            ErrorMessage = new List<string> { message }
        };
    }

    private async Task<ApplicationUser?> FindUserFromAccessTokenAsync(string? accessToken)
    {
        ClaimsPrincipal principal;
        try
        {
            principal = GetPrincipalFromExpiredToken(accessToken);
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return string.IsNullOrEmpty(userId) ? null : await _userManager.FindByIdAsync(userId);
    }

    public async Task<(Result Result, string UserId)> CreateUserAsync(string fullName, string userName, string email, string password, long appRoleId, string appRoleName, long organizationId = 0, string organizationName = "")
    {
        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            FullName = fullName,
            AppRoleId = appRoleId,
            AppRoleName = appRoleName,
        };

        var result = await _userManager.CreateAsync(user, password);

        return (result.ToApplicationResult(), user.Id);
    }
    public async Task<ResponseDto> AdminResetPassword(string id)
    {
        var response = new ResponseDto();
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            response.IsSuccess = false;
            response.DisplayMessage = "User does not exist";
            return response;
        }

        var code = await _userManager.GeneratePasswordResetTokenAsync(user);

        var password = GenerateTemporaryPassword();
        var result = await _userManager.ResetPasswordAsync(user, code, password);
        if (result.Succeeded)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _userManager.UpdateAsync(user);

            response.DisplayMessage = $"Password has been reset to {password}";
            return response;
        }
        response.IsSuccess = false;
        response.DisplayMessage = result.Errors.FirstOrDefault()?.Description ?? "Password reset failed";
        response.ErrorMessage = result.Errors.Select(e => e.Description).ToList();
        return response;
    }

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%^&*";
        const string all = upper + lower + digits + symbols;

        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
        };
        while (chars.Count < 12)
        {
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        }

        var shuffled = chars.ToArray();
        RandomNumberGenerator.Shuffle(shuffled.AsSpan());
        return new string(shuffled);
    }
    public async Task<ResponseDto> LockAccount(string id)
    {
        var response = new ResponseDto();
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            response.IsSuccess = false;
            response.DisplayMessage = "User does not exist";
            return response;
        }

        user.LockoutEnd = _dateTime.Now.AddYears(100);
        user.LockoutEnabled = true;
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            response.DisplayMessage = $"User is now disabled";
            return response;
        }
        response.IsSuccess = false;
        response.DisplayMessage = result.Errors.FirstOrDefault()?.Description ?? "Failed to lock account";
        return response;
    }

    public async Task<bool> IsInRoleAsync(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user != null && await _userManager.IsInRoleAsync(user, role);
    }

    public async Task<bool> AuthorizeAsync(string userId, string policyName)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return false;
        }

        var principal = await _userClaimsPrincipalFactory.CreateAsync(user);

        var result = await _authorizationService.AuthorizeAsync(principal, policyName);

        return result.Succeeded;
    }

    public async Task<Result> DeleteUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user != null ? await DeleteUserAsync(user) : Result.Success();
    }

    public async Task<ResponseDto> GetUsers(int pageNumber, int pageSize, string search, string? appRoleId = null, string? organizationId = null)
    {
        var where = BuildDynamicWhereClause<ApplicationUser>(search, "FullName", "Email", "UserName");
        var query = _userManager.Users.AsNoTracking().Where(where);

        if (!string.IsNullOrEmpty(appRoleId))
        {
            var decAppRoleId = _encryptionService.GetDecryptedId(appRoleId);
            query = query.Where(u => u.AppRoleId == decAppRoleId);
        }

        var selectedQuery = query.OrderBy(m => m.Id)
            .Select(u => new UsersVm
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? "",
                UserName = u.UserName ?? "",
                AccessFailedCount = u.AccessFailedCount,
                AppRoleId = u.AppRoleId,
                AppRoleName = u.AppRoleName,
                LastLogin = u.LastLogin
            });

        var result = await selectedQuery.PaginatedListAsync(pageNumber, pageSize);
        return new ResponseDto
        {
            Result = JsonConvert.SerializeObject(result),
        };
    }

    #region Private Methods
    private sealed record SearchTerm(string Value);

    public Expression<Func<T, bool>> BuildDynamicWhereClause<T>(string searchValue, params string[] propertyNames)
    {
        var predicate = PredicateBuilder.New<T>(true);

        if (!string.IsNullOrWhiteSpace(searchValue) && propertyNames != null && propertyNames.Length > 0)
        {
            var searchTerms = searchValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var parameter = Expression.Parameter(typeof(T), "entity");

            foreach (var propertyName in propertyNames)
            {
                var propertyInfo = typeof(T).GetProperty(propertyName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (propertyInfo != null && (propertyInfo.PropertyType == typeof(string) || propertyInfo.PropertyType.IsValueType || (Nullable.GetUnderlyingType(propertyInfo.PropertyType) != null && Nullable.GetUnderlyingType(propertyInfo.PropertyType) == typeof(string))))
                {
                    Expression propertyExpression = Expression.Property(parameter, propertyInfo);

                    // Convert to string for consistent searching
                    if (propertyInfo.PropertyType != typeof(string))
                    {
                        propertyExpression = Expression.Call(propertyExpression, "ToString", Type.EmptyTypes);
                    }

                    var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;

                    foreach (var searchTerm in searchTerms)
                    {
                        // Member access on a captured object is sent as a SQL parameter, so query plans are reused.
                        var searchTermExpression = Expression.Property(Expression.Constant(new SearchTerm(searchTerm)), nameof(SearchTerm.Value));
                        var containsCall = Expression.Call(propertyExpression, containsMethod, searchTermExpression);

                        predicate = predicate.Or(Expression.Lambda<Func<T, bool>>(containsCall, parameter));
                    }
                }
                else
                {
                    // Handle cases where the property doesn't exist or is not a string (or convertible to string)
                    // You might want to log a warning or throw an exception depending on your needs.
                    //Console.WriteLine($"Warning: Property '{propertyName}' not found or not a string/convertible to string on type '{typeof(T).Name}'.");
                }
            }
        }

        return predicate;
    }
    public async Task<Result> DeleteUserAsync(ApplicationUser user)
    {
        var result = await _userManager.DeleteAsync(user);

        return result.ToApplicationResult();
    }
    private string CreateToken(ClaimsIdentity claimsIdentity)
    {
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = claimsIdentity,
            Expires = _dateTime.Now.AddMinutes(_jwt.TokenValidityInMinutes),
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            SigningCredentials = new SigningCredentials
                                    (new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                                    SecurityAlgorithms.HmacSha512Signature)
        };
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
    private static string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
    private static string HashRefreshToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static bool RefreshTokenMatches(string? storedHash, string? presentedToken)
    {
        if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(presentedToken))
            return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(storedHash),
            Encoding.UTF8.GetBytes(HashRefreshToken(presentedToken)));
    }
    private ClaimsPrincipal GetPrincipalFromExpiredToken(string? token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = _jwt.Issuer,
            ValidAudience = _jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = false,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha512]
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
        if (securityToken is not JwtSecurityToken jwtSecurityToken || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha512, StringComparison.InvariantCultureIgnoreCase))
            throw new SecurityTokenException("Invalid token");

        return principal;

    }

    #endregion
}