using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;

namespace Application.Roles.Commands;

public record UpdateRoleMatrixCommand : IRequest<ResponseDto>
{
    public string RoleId { get; set; } = null!;
    public string PermissionId { get; set; } = null!;
    public bool HasPermission { get; set; }
}

internal class UpdateRoleMatrixCommandHandler : IRequestHandler<UpdateRoleMatrixCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IEncryptionService _encryptionService;

    public UpdateRoleMatrixCommandHandler(IApplicationDbContext context, IEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
    }

    public async Task<ResponseDto> Handle(UpdateRoleMatrixCommand request, CancellationToken cancellationToken)
    {
        var roleId = _encryptionService.GetDecryptedId(request.RoleId);

        if (request.HasPermission)
        {
            _context.AppRolePermissions.Add(new AppRolePermission { AppRoleId = roleId, PermissionId = request.PermissionId });
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var appPermission = await _context.AppRolePermissions.FirstOrDefaultAsync(m => m.AppRoleId == roleId && m.PermissionId == request.PermissionId, cancellationToken);
            if (appPermission != null)
            {
                _context.AppRolePermissions.Remove(appPermission);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }


        return new ResponseDto
        {
            DisplayMessage = "Role matrix was updated successfully"
        };
    }

}
