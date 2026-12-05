using Application.Common.Interfaces;
using Application.Common.Models;
using Application.Common.Security;
using Domain.Entities;

namespace Application.Authentication.Commands
{
    [SensitiveRequest]
    public record LoginCommand : IRequest<ResponseDto<TokenVm>>
    {
        public string Username { get; init; } = null!;
        public string Password { get; init; } = null!;
    }
    public class LoginCommandHandler : IRequestHandler<LoginCommand, ResponseDto<TokenVm>>
    {
        private const int MaxLoggedUsernameLength = 256;
        private readonly IIdentityService _identityService;
        private IEncryptionService _encryptionService;
        private readonly IDateTime _dateTime;
        private readonly IApplicationDbContext _context;
        private readonly IUser _currentUser;
        public LoginCommandHandler(IApplicationDbContext context, IDateTime dateTime, IIdentityService identityService, IEncryptionService encryptionService, IUser currentUser)
        {
            _identityService = identityService;
            _encryptionService = encryptionService;
            _dateTime = dateTime;
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<ResponseDto<TokenVm>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            string username;
            string password;
            try
            {
                username = _encryptionService.DecryptAes(request.Username);
                password = _encryptionService.DecryptAes(request.Password);
            }
            catch (ArgumentException)
            {
                return new ResponseDto<TokenVm>
                {
                    IsSuccess = false,
                    DisplayMessage = "Invalid username or password",
                    ErrorMessage = new List<string> { "Invalid username or password" }
                };
            }

            var response = await _identityService.LoginAsync(username, password);
            await LogAuthentication(username, response.IsSuccess ? "Login" : "LoginFailed", cancellationToken);
            return response;
        }
        private async Task LogAuthentication(string username, string action, CancellationToken cancellationToken)
        {
            var log = new LoginLog
            {
                Username = username.Length > MaxLoggedUsernameLength ? username[..MaxLoggedUsernameLength] : username,
                IpAddress = _currentUser.IpAddress ?? "NA",
                DateAdded = _dateTime.Now,
                Action = action,
            };
            _context.LoginLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
