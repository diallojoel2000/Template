using FluentValidation;

namespace Application.Common.Models;
public record NinDetail
{
    public string Token { get; init; } = null!;
    public string OtpUrl { get; init; } = null!;
    public string CitizenInfoUrl { get; init; } = null!;
}

public class NinDetailValidator : AbstractValidator<NinDetail>
{
    public NinDetailValidator()
    {
        RuleFor(m => m.Token).NotEmpty().WithMessage("Token must not be empty");
        RuleFor(m => m.OtpUrl).NotEmpty().Must(IsAbsoluteUrl).WithMessage("OtpUrl must have an absolute Url");
        RuleFor(m => m.CitizenInfoUrl).NotEmpty().Must(IsAbsoluteUrl).WithMessage("CitizenInfoUrl must have an absolute Url");
    }
    private static bool IsAbsoluteUrl(string? url) => Uri.IsWellFormedUriString(url, UriKind.Absolute);
}