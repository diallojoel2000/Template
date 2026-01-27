using Application.Common.Interfaces;
using Application.Common.Mappings;
using Domain.Entities;

namespace Application.Roles.Queries;
public class AppRoleVm : IMapFrom<AppRole>
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public void Mapping(Profile profile, IEncryptionService encryptionService)
    {
        profile.CreateMap<AppRole, AppRoleVm>();
    }
}
