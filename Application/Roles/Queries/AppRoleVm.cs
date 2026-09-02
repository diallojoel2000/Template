using Application.Common.Interfaces;
using Domain.Entities;
using Mapster;

namespace Application.Roles.Queries;

public class AppRoleVm : IMapFromType<AppRole>
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService)
    {
        config.NewConfig<AppRole, AppRoleVm>()
        .Map(m => m.Id, s => encryptionService.UrlSafeEncryptAes(s.Id.ToString()));
    }
}
