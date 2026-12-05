using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models;
using Application.Common.Security;

namespace Application.Users;

[SensitiveRequest]
public record CreateUserCommand : IRequest<ResponseDto>
{
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string AppRoleId { get; set; } = null!;
}

internal class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, ResponseDto>
{
    private readonly IIdentityService _identityServices;
    private readonly IEncryptionService _encryptionService;
    private readonly IApplicationDbContext _context;

    public CreateUserCommandHandler(IIdentityService identityService, IEncryptionService encryptionService, IApplicationDbContext context)
    {
        _identityServices = identityService;
        _encryptionService = encryptionService;
        _context = context;
    }

    public async Task<ResponseDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var response = new ResponseDto();
        long roleId = 0;
        string roleName = "";
        if (!string.IsNullOrEmpty(request.AppRoleId))
        {
            var appRoleId = _encryptionService.GetDecryptedId(request.AppRoleId);
            var appRole = await _context.AppRoles.FirstOrDefaultAsync(m => m.Id == appRoleId, cancellationToken)
                          ?? throw new NotFoundException(nameof(Domain.Entities.AppRole), request.AppRoleId);
            roleId = appRole.Id;
            roleName = appRole.Name;
        }


        var result = await _identityServices.CreateUserAsync(
            request.FullName,
            request.UserName,
            request.Email,
            request.Password,
            roleId,
            roleName);

        if (!result.Result.Succeeded)
        {
            response.IsSuccess = false;
            response.DisplayMessage = result.Result.Errors.FirstOrDefault() ?? "Failed to create user";
            response.ErrorMessage = result.Result.Errors.ToList();
            return response;
        }

        response.DisplayMessage = "User was created successfully";
        return response;
    }
}
