using Microsoft.AspNetCore.Identity.UI.Services;

namespace Cartify.Services
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email,
                                   string subject,
                                   string htmlMessage)
        {
            return Task.CompletedTask;
        }
    }
}