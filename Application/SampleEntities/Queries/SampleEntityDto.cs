using Application.Common.Interfaces;
using Application.Common.Mappings;
using Domain.Entities;

namespace Application.SampleEntities.Queries;
public class SampleEntityDto : IMapFrom<SampleEntity>
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public void Mapping(Profile profile, IEncryptionService encryptionService)
    {
        profile.CreateMap<SampleEntity, SampleEntityDto>()
            .ForMember(m => m.Id, opt => opt.MapFrom(s => encryptionService.UrlSafeEncryptAes(s.Id.ToString())));

    }
}
