using Application.Common.Interfaces;
using Mapster;
using System.Reflection;

namespace Application.Common.Mappings;
public static class MappingProfile
{
    public static TypeAdapterConfig ApplyMappingsFromAssembly(this TypeAdapterConfig config, Assembly assembly)
    {
        ApplyMappingsFromAssemblyCore(config, assembly);
        return config;
    }
    public static TypeAdapterConfig ApplyMappingsFromAssembly(this TypeAdapterConfig config, Assembly assembly, IEncryptionService encryptionService)
    {
        ApplyMappingsFromAssemblyCore(config, assembly, encryptionService);
        return config;
    }
    private static void ApplyMappingsFromAssemblyCore(TypeAdapterConfig config, Assembly assembly)
    {
        var mapFromType = typeof(IMapFromType<>);

        var mappingMethodName = nameof(IMapFromType<object>.Mapping);

        bool HasInterface(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == mapFromType;

        var types = assembly.GetExportedTypes().Where(t => t.GetInterfaces().Any(HasInterface)).ToList();

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type);

            if (instance == null) continue;

            var methodInfo = type.GetMethod(mappingMethodName);
            if (methodInfo == null) continue;
            ParameterInfo[] parameters = methodInfo!.GetParameters();
            var args = new List<object>();
            args.Add(config);
            
            if (parameters.Length > 1) 
            {
                for (int i = 1; i < parameters.Length; i++)
                {
                    var clas = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(s => s.GetTypes())
                    .FirstOrDefault(p => parameters[i].ParameterType.IsAssignableFrom(p));
                        
                        if (clas == null) continue;

                        var ins = Activator.CreateInstance(clas);
                         if (ins == null) continue;
                        args.Add(ins);
                }
                
            }
            
                methodInfo.Invoke(instance, args.ToArray());
            }
            
    }

    private static void ApplyMappingsFromAssemblyCore(TypeAdapterConfig config, Assembly assembly, IEncryptionService encryptionService)
    {
        var mapFromType = typeof(IMapFromType<>);
        var mappingMethodName = nameof(IMapFromType<object>.Mapping);

        var types = assembly.GetExportedTypes()
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == mapFromType))
            .ToList();

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type);
            if (instance == null) continue;
            var methodInfo = type.GetMethod(mappingMethodName, new[] { typeof(TypeAdapterConfig), typeof(IEncryptionService) });
            if (methodInfo != null)
            {
                methodInfo.Invoke(instance, new object[] { config, encryptionService });
                continue;
            }
            type.GetMethod(mappingMethodName, new[] { typeof(TypeAdapterConfig) })?.Invoke(instance, new object[] { config });
        }
    }
}
