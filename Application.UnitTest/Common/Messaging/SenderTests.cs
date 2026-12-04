using Application.Common.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Application.UnitTest.Common.Messaging;

public class SenderTests
{
    public record Ping(string Value) : IRequest<string>;

    public class PingHandler : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken) =>
            Task.FromResult($"pong:{request.Value}");
    }

    public class ThrowingPingHandler : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken) =>
            throw new InvalidCastException("boom");
    }

    public class RecordingHandler(List<string> calls) : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken)
        {
            calls.Add("handler");
            return Task.FromResult("ok");
        }
    }

    public class RecordingBehaviourA(List<string> calls) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> Handle(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            calls.Add("A-in");
            var result = await next();
            calls.Add("A-out");
            return result;
        }
    }

    public class RecordingBehaviourB(List<string> calls) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> Handle(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            calls.Add("B-in");
            var result = await next();
            calls.Add("B-out");
            return result;
        }
    }

    public class ShortCircuitBehaviour : IPipelineBehavior<Ping, string>
    {
        public Task<string> Handle(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken) =>
            Task.FromResult("short-circuit");
    }

    public class NotARequest;

    private static ISender CreateSender(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        return new Sender(services.BuildServiceProvider());
    }

    [Fact]
    public async Task Send_InvokesHandlerAndReturnsResponse()
    {
        var sender = CreateSender(s => s.AddTransient<IRequestHandler<Ping, string>, PingHandler>());

        var result = await sender.Send(new Ping("x"));

        result.Should().Be("pong:x");
    }

    [Fact]
    public async Task Send_RunsBehavioursInRegistrationOrder()
    {
        var calls = new List<string>();
        var sender = CreateSender(s =>
        {
            s.AddSingleton(calls);
            s.AddTransient<IRequestHandler<Ping, string>, RecordingHandler>();
            s.AddTransient<IPipelineBehavior<Ping, string>, RecordingBehaviourA>();
            s.AddTransient<IPipelineBehavior<Ping, string>, RecordingBehaviourB>();
        });

        await sender.Send(new Ping("x"));

        calls.Should().Equal("A-in", "B-in", "handler", "B-out", "A-out");
    }

    [Fact]
    public async Task Send_BehaviourThatSkipsNext_ShortCircuitsHandler()
    {
        var calls = new List<string>();
        var sender = CreateSender(s =>
        {
            s.AddSingleton(calls);
            s.AddTransient<IRequestHandler<Ping, string>, RecordingHandler>();
            s.AddTransient<IPipelineBehavior<Ping, string>, ShortCircuitBehaviour>();
        });

        var result = await sender.Send(new Ping("x"));

        result.Should().Be("short-circuit");
        calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Send_HandlerException_PropagatesUnchanged()
    {
        var sender = CreateSender(s => s.AddTransient<IRequestHandler<Ping, string>, ThrowingPingHandler>());

        var act = () => sender.Send(new Ping("x"));

        (await act.Should().ThrowAsync<InvalidCastException>()).WithMessage("boom");
    }

    [Fact]
    public async Task Send_MissingHandler_ThrowsInvalidOperationException()
    {
        var sender = CreateSender(_ => { });

        var act = () => sender.Send(new Ping("x"));

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Send_NullRequest_ThrowsArgumentNullException()
    {
        var sender = CreateSender(_ => { });

        var act = () => sender.Send((IRequest<string>)null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task SendObject_WithBaseRequestVariable_InvokesHandler()
    {
        var sender = CreateSender(s => s.AddTransient<IRequestHandler<Ping, string>, PingHandler>());
        IBaseRequest request = new Ping("x");

        var result = await sender.Send((object)request);

        result.Should().Be("pong:x");
    }

    [Fact]
    public async Task SendObject_NotARequest_ThrowsArgumentException()
    {
        var sender = CreateSender(_ => { });

        var act = () => sender.Send(new NotARequest());

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
