using Application.Common.Behaviours;
using Application.Common.Interfaces;
using Application.Common.Messaging;
using FluentValidation;
using Mapster;
using System.Reflection;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton(sp =>
        {
            var config = new TypeAdapterConfig();
            config.ApplyMappingsFromAssembly(Assembly.GetExecutingAssembly(), sp.GetRequiredService<IEncryptionService>());
            config.Compile();
            return config;
        });
        services.AddScoped<IMapper, ServiceMapper>();

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddScoped<ISender, Sender>();
        AddRequestHandlers(services, Assembly.GetExecutingAssembly());

        // Registration order is pipeline order: first registered is outermost.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehaviour<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehaviour<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));

        return services;
    }

    private static void AddRequestHandlers(IServiceCollection services, Assembly assembly)
    {
        var registered = new Dictionary<Type, Type>();

        foreach (var type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
                continue;

            foreach (var handlerInterface in type.GetInterfaces())
            {
                if (!handlerInterface.IsGenericType || handlerInterface.GetGenericTypeDefinition() != typeof(IRequestHandler<,>))
                    continue;

                if (registered.TryGetValue(handlerInterface, out var existing))
                    throw new InvalidOperationException(
                        $"Multiple handlers registered for {handlerInterface.GenericTypeArguments[0].Name}: {existing.FullName} and {type.FullName}.");

                registered[handlerInterface] = type;
                services.AddTransient(handlerInterface, type);
            }
        }
    }
}
