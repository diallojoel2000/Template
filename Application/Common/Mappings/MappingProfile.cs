using Application.Common.Interfaces;
using System.Reflection;

namespace Application.Common.Mappings;
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        ApplyMappingsFromAssembly(Assembly.GetExecutingAssembly());
    }
    public MappingProfile(IEncryptionService encryptionService)
    {
        ApplyMappingsFromAssembly(Assembly.GetExecutingAssembly(), encryptionService);
    }
    private void ApplyMappingsFromAssembly(Assembly assembly)
    {
        var mapFromType = typeof(IMapFrom<>);

        var mappingMethodName = nameof(IMapFrom<object>.Mapping);

        bool HasInterface(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == mapFromType;

        var types = assembly.GetExportedTypes().Where(t => t.GetInterfaces().Any(HasInterface)).ToList();

        var argumentTypes = new Type[] { typeof(Profile) };

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type);

            var methodInfo = type.GetMethod(mappingMethodName);
            ParameterInfo[] parameters = methodInfo!.GetParameters();
            var args = new List<object>();
            args.Add(this);
            
            if (parameters.Length > 1) 
            {
                for (int i = 1; i < parameters.Length; i++)
                {
                    var clas = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(s => s.GetTypes())
                    .FirstOrDefault(p => parameters[i].ParameterType.IsAssignableFrom(p));
                        var ins = Activator.CreateInstance(clas);
                        args.Add(ins);
                }
                
            }
            
            if (methodInfo != null)
            {
                methodInfo.Invoke(instance, args.ToArray());
            }
            else
            {
                var interfaces = type.GetInterfaces().Where(HasInterface).ToList();

                if (interfaces.Count > 0)
                {
                    foreach (var @interface in interfaces)
                    {
                        var interfaceMethodInfo = @interface.GetMethod(mappingMethodName, argumentTypes);

                        interfaceMethodInfo?.Invoke(instance, new object[] { this });
                    }
                }
            }
        }
    }

    private void ApplyMappingsFromAssembly(Assembly assembly, IEncryptionService encryptionService)
    {
        var mapFromType = typeof(IMapFrom<>);
        var mappingMethodName = nameof(IMapFrom<object>.Mapping);

        var types = assembly.GetExportedTypes()
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == mapFromType))
            .ToList();

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type);

            var methodInfo = type.GetMethod(mappingMethodName, new[] { typeof(Profile), typeof(IEncryptionService) });
            if (methodInfo != null)
            {
                methodInfo.Invoke(instance, new object[] { this, encryptionService });
            }
            else
            {
                var interfaceMethodInfo = type.GetInterfaceMap(mapFromType).TargetMethods
                    .FirstOrDefault(m => m.Name == mappingMethodName);
                interfaceMethodInfo?.Invoke(instance, new object[] { this, encryptionService });
            }
        }
    }
}
