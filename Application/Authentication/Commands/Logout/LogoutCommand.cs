using Application.Common.Interfaces;

namespace Application.Authentication.Commands;

public record LogoutCommand : IRequest<bool>
{
    public string? Token { get; init; }
}

internal class LogoutCommandHandler : IRequestHandler<LogoutCommand, bool>
{
    private readonly IIdentityService _identityService;

    public LogoutCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await _identityService.LogoutAsync(request.Token, cancellationToken);
        return true;
    }
}
