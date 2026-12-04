using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common.Messaging;

internal sealed class Sender : ISender
{
    private static readonly ConcurrentDictionary<Type, RequestHandlerWrapper> Wrappers = new();

    private readonly IServiceProvider _serviceProvider;

    public Sender(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = Wrappers.GetOrAdd(request.GetType(), static requestType =>
            CreateWrapper(requestType, typeof(TResponse)));

        return ((RequestHandlerWrapper<TResponse>)wrapper).Handle(request, _serviceProvider, cancellationToken);
    }

    public async Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var requestInterface = requestType.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>))
            ?? throw new ArgumentException($"{requestType.Name} does not implement {typeof(IRequest<>).Name}.", nameof(request));

        var wrapper = Wrappers.GetOrAdd(requestType, static (type, responseType) =>
            CreateWrapper(type, responseType), requestInterface.GetGenericArguments()[0]);

        return await wrapper.HandleBoxed(request, _serviceProvider, cancellationToken);
    }

    private static RequestHandlerWrapper CreateWrapper(Type requestType, Type responseType) =>
        (RequestHandlerWrapper)Activator.CreateInstance(
            typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(requestType, responseType))!;

    private abstract class RequestHandlerWrapper
    {
        public abstract Task<object?> HandleBoxed(object request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
    }

    private abstract class RequestHandlerWrapper<TResponse> : RequestHandlerWrapper
    {
        public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
    }

    private sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override async Task<object?> HandleBoxed(object request, IServiceProvider serviceProvider, CancellationToken cancellationToken) =>
            await Handle((IRequest<TResponse>)request, serviceProvider, cancellationToken);

        public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();
            var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().ToArray();

            RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(typedRequest, cancellationToken);
            for (var i = behaviors.Length - 1; i >= 0; i--)
            {
                var behavior = behaviors[i];
                var next = pipeline;
                pipeline = () => behavior.Handle(typedRequest, next, cancellationToken);
            }

            return pipeline();
        }
    }
}
