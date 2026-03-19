using Application.Common.Interfaces;
using Application.Common.Mappings;
using Domain.Entities;
using Mapster;

namespace Application.SampleEntities.Queries;
public class SampleEntityDto : IMapFromType<SampleEntity>
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService)
    {
        config.NewConfig<SampleEntity, SampleEntityDto>()
            .Map(m => m.Id, s => encryptionService.UrlSafeEncryptAes(s.Id.ToString()));

    }
}
