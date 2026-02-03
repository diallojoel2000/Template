using Application.Common.Interfaces;
using Application.Common.Models;

namespace Application.Authentication.Commands;

public record RefreshTokenCommand:IRequest<ResponseDto>
{
    public string? Token { get; init; }
    public string? RefreshToken { get; init; }
}
internal class HandleRefreshTokenCommand : IRequestHandler<RefreshTokenCommand, ResponseDto>
{
    private readonly IIdentityService _identityService;
    private readonly IUser _currentUser;

    public HandleRefreshTokenCommand(IIdentityService identityService, IUser currentUser)
    {
        _identityService = identityService;
        _currentUser = currentUser;
    }
    public async Task<ResponseDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var response = new ResponseDto();
        if (string.IsNullOrEmpty(_currentUser.Username))
        {
            response.IsSuccess = false;
            response.DisplayMessage = "Username cannot be empty";
            return response;
        }
        response = await _identityService.RefreshToken(_currentUser.Username, request.Token??"", request.RefreshToken, cancellationToken);
        return response;
    }

    
}
