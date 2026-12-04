using Application.Authentication.Commands;
using Application.Common.Behaviours;
using Application.Common.Interfaces;
using Application.Common.Messaging;
using Application.Common.Models;
using Application.Common.Security;
using FluentValidation;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ValidationException = Application.Common.Exceptions.ValidationException;

namespace Application.UnitTest.Common.Messaging;

public class ApplicationPipelineTests
{
    public record ValidatedRequest(string Name) : IRequest<string>;

    public class ValidatedRequestHandler : IRequestHandler<ValidatedRequest, string>
    {
        public Task<string> Handle(ValidatedRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(request.Name);
    }

    public class ValidatedRequestValidator : AbstractValidator<ValidatedRequest>
    {
        public ValidatedRequestValidator() => RuleFor(x => x.Name).NotEmpty();
    }

    [Authorize]
    public record SecuredRequest : IRequest<string>;

    public class SecuredRequestHandler : IRequestHandler<SecuredRequest, string>
    {
        public Task<string> Handle(SecuredRequest request, CancellationToken cancellationToken) =>
            Task.FromResult("secret");
    }

    private static ServiceProvider BuildProvider(string? userId = null, Action<IServiceCollection>? configure = null)
    {
        var user = new Mock<IUser>();
        user.SetupGet(u => u.Id).Returns(userId);

        var services = new ServiceCollection();
        services.AddSingleton(user.Object);
        services.AddSingleton(Mock.Of<IIdentityService>());
        services.AddSingleton(Mock.Of<IEncryptionService>());
        services.AddSingleton(Mock.Of<IApplicationDbContext>());
        services.AddSingleton(Mock.Of<IDateTime>());
        services.AddSingleton(Mock.Of<IIdentityRoleServices>());
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddApplicationServices();
        configure?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = false, ValidateScopes = true });
    }

    [Fact]
    public void Behaviours_ResolveInPipelineOrder()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        var behaviours = scope.ServiceProvider
            .GetServices<IPipelineBehavior<LoginCommand, ResponseDto<TokenVm>>>()
            .Select(b => b.GetType().GetGenericTypeDefinition())
            .ToArray();

        behaviours.Should().Equal(
            typeof(LoggingBehaviour<,>),
            typeof(UnhandledExceptionBehaviour<,>),
            typeof(AuthorizationBehaviour<,>),
            typeof(ValidationBehaviour<,>),
            typeof(PerformanceBehaviour<,>));
    }

    [Fact]
    public void AllApplicationHandlers_Resolve()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        var handlerInterfaces = typeof(LoginCommand).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces().Select(i => (Implementation: t, Interface: i)))
            .Where(x => x.Interface.IsGenericType && x.Interface.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
            .ToList();

        handlerInterfaces.Should().NotBeEmpty();
        handlerInterfaces.Should().Contain(x => !x.Implementation.IsPublic);

        foreach (var (implementation, handlerInterface) in handlerInterfaces)
        {
            scope.ServiceProvider.GetRequiredService(handlerInterface).Should().BeOfType(implementation);
        }
    }

    [Fact]
    public async Task Send_InvalidRequest_ThrowsValidationException()
    {
        using var provider = BuildProvider(configure: s =>
        {
            s.AddTransient<IRequestHandler<ValidatedRequest, string>, ValidatedRequestHandler>();
            s.AddTransient<IValidator<ValidatedRequest>, ValidatedRequestValidator>();
        });
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var act = () => sender.Send(new ValidatedRequest(""));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Send_ValidRequest_ReturnsHandlerResult()
    {
        using var provider = BuildProvider(configure: s =>
        {
            s.AddTransient<IRequestHandler<ValidatedRequest, string>, ValidatedRequestHandler>();
            s.AddTransient<IValidator<ValidatedRequest>, ValidatedRequestValidator>();
        });
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new ValidatedRequest("abc"));

        result.Should().Be("abc");
    }

    [Fact]
    public async Task Send_AuthorizeRequestWithUnauthenticatedUser_ThrowsUnauthorizedAccessException()
    {
        using var provider = BuildProvider(userId: null, configure: s =>
            s.AddTransient<IRequestHandler<SecuredRequest, string>, SecuredRequestHandler>());
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var act = () => sender.Send(new SecuredRequest());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Send_AuthorizeRequestWithAuthenticatedUser_ReturnsHandlerResult()
    {
        using var provider = BuildProvider(userId: "user-1", configure: s =>
            s.AddTransient<IRequestHandler<SecuredRequest, string>, SecuredRequestHandler>());
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new SecuredRequest());

        result.Should().Be("secret");
    }
}
