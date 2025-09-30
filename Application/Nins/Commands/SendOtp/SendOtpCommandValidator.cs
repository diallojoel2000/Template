using FluentValidation;

namespace Application.Nins.Commands.SendOtp;
public class SendOtpCommandValidator : AbstractValidator<SendOtpCommand>
{
    public SendOtpCommandValidator()
    {
        RuleFor(x => x.Nin).NotEmpty();
    }
}
