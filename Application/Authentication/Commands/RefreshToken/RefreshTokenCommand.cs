using Application.Common.Interfaces;
using Application.Common.Models;

namespace Application.Authentication.Commands;

public record RefreshTokenCommand : IRequest<ResponseDto>
{
    public string? Token { get; init; }
}
internal class HandleRefreshTokenCommand : IRequestHandler<RefreshTokenCommand, ResponseDto>
{
    private readonly IIdentityService _identityService;

    public HandleRefreshTokenCommand(IIdentityService identityService)
    {
        _identityService = identityService;
    }
    public Task<ResponseDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        return _identityService.RefreshToken(request.Token ?? "", cancellationToken);
    }
}
