using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Application.Roles.Commands;
public record UpdateRoleMatrixCommand : IRequest<ResponseDto>
{
    public long RoleId { get; set; }
    public string PermissionId { get; set; } = null!;
    public bool HasPermission { get; set; }
}

internal class UpdateRoleMatrixCommandHandler : IRequestHandler<UpdateRoleMatrixCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityRoleServices _identityRoleService;
    public UpdateRoleMatrixCommandHandler(IApplicationDbContext context, IIdentityRoleServices identityRoleService)
    {
        _context = context;
        _identityRoleService = identityRoleService;
    }
    public async Task<ResponseDto> Handle(UpdateRoleMatrixCommand request, CancellationToken cancellationToken)
    {
        //await _userManager.AddToRolesAsync(administrator, new[] { manageUserRole.Name, manageRole.Name });
        

        if (request.HasPermission)
        {
            //Search to all UsersId with AppRole "Super Admin"  from AppUser
            //Add to all their permissions
            _context.AppRolePermissions.Add(new AppRolePermission { AppRoleId = request.RoleId, PermissionId = request.PermissionId });
            await _context.SaveChangesAsync(cancellationToken);

            await _context.Database.ExecuteSqlRawAsync(
            "INSERT INTO AspNetUserRoles (UserId, RoleId) SELECT Id, @permissionId FROM AspNetUsers WHERE AppRoleId = @roleId",
                    new[]
                        {
                            new SqlParameter("@roleId", request.RoleId),
                            new SqlParameter("@permissionId",request.PermissionId)
                        }, cancellationToken
                );
        }
        else
        {
            
            var appPermission = _context.AppRolePermissions.First(m => m.AppRoleId == request.RoleId && m.PermissionId == request.PermissionId);
            _context.AppRolePermissions.Remove(appPermission);
            await _context.SaveChangesAsync(cancellationToken);

            var row = await _context.Database.ExecuteSqlRawAsync("delete AspNetUserRoles where UserId in (select id from AspNetUsers where AppRoleId = @roleId) and RoleId = @permissionId", new[]
                {
                    new SqlParameter("@roleId", request.RoleId),
                    new SqlParameter("@permissionId",request.PermissionId)
                }, cancellationToken);

        }
        
        
        return new ResponseDto
        {
            DisplayMessage = "Role matrix was updated successfully"
        };
    }

}
