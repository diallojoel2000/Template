using Application.Common.Interfaces;
using Mapster;

namespace Application.Common.Mappings;
public interface IMapFromType<T>
{
    void Mapping(TypeAdapterConfig config) => config.NewConfig(typeof(T), GetType());
    void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService) => config.NewConfig(typeof(T), GetType());
    
}
