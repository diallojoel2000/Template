using FluentValidation;

namespace Application.Common.Models;

public record EmailAttachment
{
    public byte[] File { get; init; } = null!;
    public string FileName { get; init; } = null!;
    public string MediaType { get; init; } = null!;
}
public class EmailAttachmentValidator : AbstractValidator<EmailAttachment>
{
    public EmailAttachmentValidator()
    {
        RuleFor(x => x.File).NotEmpty().WithMessage("Attachment file cannot be empty.");
        RuleFor(x => x.FileName).NotEmpty().WithMessage("Attachment file name cannot be empty.");
        RuleFor(x => x.MediaType).NotEmpty().WithMessage("Attachment media type cannot be empty.");
    }
}
public record EmailSettings
{
    public bool UseSsl { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string ServerName { get; init; } = null!;
    public int Port { get; init; }
    public string ReturnAddress { get; init; } = null!;
    public string SenderName { get; init; } = null!;
    public string Template { get; init; } = null!;
    public bool Disabled { get; init; }
}
public class EmailSettingsValidator : AbstractValidator<EmailSettings>
{
    public EmailSettingsValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("Email username is required.");
        RuleFor(x => x.ServerName).NotEmpty().WithMessage("Email server name is required.");
        RuleFor(x => x.Port).GreaterThan(0).WithMessage("Email port must be greater than zero.");
        RuleFor(x => x.ReturnAddress).NotEmpty().WithMessage("Email return address is required.");
        RuleFor(x => x.SenderName).NotEmpty().WithMessage("Email sender name is required.");
    }
}