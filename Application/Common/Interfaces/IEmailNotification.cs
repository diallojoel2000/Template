using Application.Common.Models;

namespace Application.Common.Interfaces;

public interface IEmailNotification
{
    Task SendAsync(string email, List<string> cc, string subject, string message, EmailAttachment? attachment = null);
}
