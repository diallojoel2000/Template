using Application.Common.Interfaces;
using Application.Common.Mappings;
using Domain.Entities;
using Mapster;

namespace Application.Roles.Queries;
public class AppRoleVm : IMapFromType<AppRole>
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService)
    {
        config.NewConfig<AppRole, AppRoleVm>();
    }
}
