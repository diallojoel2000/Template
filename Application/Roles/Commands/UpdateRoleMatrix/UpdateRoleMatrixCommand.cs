using Application.Common.Exceptions;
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
    private readonly IIdentityRoleServices _roleServices;

    public UpdateRoleMatrixCommandHandler(IApplicationDbContext context, IEncryptionService encryptionService, IIdentityRoleServices roleServices)
    {
        _context = context;
        _encryptionService = encryptionService;
        _roleServices = roleServices;
    }

    public async Task<ResponseDto> Handle(UpdateRoleMatrixCommand request, CancellationToken cancellationToken)
    {
        var roleId = _encryptionService.GetDecryptedId(request.RoleId);

        if (!await _context.AppRoles.AnyAsync(m => m.Id == roleId, cancellationToken))
        {
            throw new NotFoundException(nameof(AppRole), request.RoleId);
        }

        var permissions = await _roleServices.GetRoles(cancellationToken);
        if (!permissions.Any(p => p.Id == request.PermissionId))
        {
            throw new NotFoundException("Permission", request.PermissionId);
        }

        var appPermission = await _context.AppRolePermissions.FirstOrDefaultAsync(m => m.AppRoleId == roleId && m.PermissionId == request.PermissionId, cancellationToken);

        if (request.HasPermission && appPermission == null)
        {
            _context.AppRolePermissions.Add(new AppRolePermission { AppRoleId = roleId, PermissionId = request.PermissionId });
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // A concurrent request may have granted the same permission first.
                if (!await PermissionExistsAsync(roleId, request.PermissionId))
                {
                    throw;
                }
            }
        }
        else if (!request.HasPermission && appPermission != null)
        {
            _context.AppRolePermissions.Remove(appPermission);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new ResponseDto
        {
            DisplayMessage = "Role matrix was updated successfully"
        };
    }

    private Task<bool> PermissionExistsAsync(long roleId, string permissionId) =>
        _context.AppRolePermissions.AsNoTracking().AnyAsync(m => m.AppRoleId == roleId && m.PermissionId == permissionId);
}
