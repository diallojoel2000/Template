using Application.Common.Interfaces;
using Application.Common.Mappings;
using Application.Common.Models;
using Domain.Entities;
using Mapster;


namespace Application.Roles.Queries;

public class RoleMatrix
{
    public List<AppRoleVm> Roles { get; set; } = new List<AppRoleVm>();
    public List<Permission> Permissions { get; set; } = new List<Permission>();
    public List<RoleMapping> RoleMappings { get; set; } = new List<RoleMapping>();
}

public class RoleMapping : IMapFromType<AppRolePermission>
{
    public string RoleId { get; set; } = null!;
    public string? PermissionId { get; set; }

    public void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService)
    {
        config.NewConfig<AppRolePermission, RoleMapping>()
            .Map(m => m.RoleId, s => encryptionService.UrlSafeEncryptAes(s.AppRoleId.ToString()));

    }
}
