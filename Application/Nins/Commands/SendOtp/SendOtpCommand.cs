using Application.Common.Interfaces;
using Application.Common.Models;

namespace Application.Nins.Commands;
public record SendOtpCommand : IRequest<ResponseDto>
{
    public string Nin { get; init; } = null!;
}

internal class SendOtpCommandHandler : IRequestHandler<SendOtpCommand, ResponseDto>
{
    private readonly INinService _ninService;
    public SendOtpCommandHandler(INinService ninService)
    {
        _ninService = ninService;
    }

    public async Task<ResponseDto> Handle(SendOtpCommand request, CancellationToken cancellationToken)
    {
        //await _ninService.SendOtp(request.Nin);
        return new ResponseDto
        {
            DisplayMessage = "OTP sent successfully. kindly validate the OTP on the NIN portal then get the validation code to continue"
        };
    }
}
