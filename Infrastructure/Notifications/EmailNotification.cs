using Application.Common.Interfaces;
using Application.Common.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Mail;

namespace Infrastructure.Notifications;

public class EmailNotification : IEmailNotification
{
    private readonly ILogger<EmailNotification> _logger;
    private readonly EmailSettings _emailSettings;
    public EmailNotification(ILogger<EmailNotification> logger, IOptions<EmailSettings> emailSettings)
    {
        _logger = logger;
        _emailSettings = emailSettings.Value;
    }
    public async Task SendAsync(string email, List<string> cc, string subject, string message, EmailAttachment? attachment = null)
    {
        if (string.IsNullOrEmpty(email))
        {
            _logger.LogError("Email address is null or empty. Skipping email sending.");
            return;
        }
        if (string.IsNullOrEmpty(subject))
        {
            _logger.LogInformation("Subject is null or empty. Skipping email sending.");
            return;
        }

        var smtp = new SmtpClient
        {
            Host = _emailSettings.ServerName,
            Port = _emailSettings.Port,
            EnableSsl = _emailSettings.UseSsl,
            Credentials = (!string.IsNullOrEmpty(_emailSettings.Username) && !string.IsNullOrEmpty(_emailSettings.Password)) ? new System.Net.NetworkCredential(_emailSettings.Username, _emailSettings.Password) : null
        };
        var mailMessage = new MailMessage
        {
            From = new MailAddress(_emailSettings.Username ?? "", _emailSettings.SenderName),
            To = { email },
            Subject = subject,
            Body = GetMessageTemplate().Replace("{MessageBody}", message),
            IsBodyHtml = true,
            DeliveryNotificationOptions = DeliveryNotificationOptions.OnSuccess | DeliveryNotificationOptions.OnFailure
        };
        mailMessage.ReplyToList.Add(new MailAddress(_emailSettings.ReturnAddress ?? ""));

        if (cc.Any())
        {
            foreach (var c in cc)
            {
                mailMessage.CC.Add(c);
            }
        }

        if (attachment != null)
        {
            var stream = new MemoryStream(attachment.File);
            stream.Position = 0;
            var mailAttachment = new Attachment(stream, attachment.FileName, attachment.MediaType);
            mailMessage.Attachments.Add(mailAttachment);
        }
        if(_emailSettings.Disabled)
        {
            _logger.LogInformation("Email sending is disabled. Email to {Email} with subject {Subject} and {Message} was not sent.", email, subject, message);
            return;
        }

        try
        {
            await smtp.SendMailAsync(mailMessage);
            _logger.LogInformation("Successfully sent email with to {Email} and subject {Subject}", email, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {Email} with subject {Subject}", email, subject);
            throw;
        }
    }
    private string GetMessageTemplate()
    {
        if(!File.Exists(_emailSettings.Template))
        {
            _logger.LogWarning("Email template file not found at {TemplatePath}. Using default template.", _emailSettings.Template);
            return string.Empty;
        }
        return File.ReadAllText(_emailSettings.Template);
    }
}