using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace BemMeCareWeb.Helpers;

public class EmailSender : IEmailSender
{
    private readonly SmtpClient _client;
    private readonly string _from;
    private readonly string _webRootPath;

    public EmailSender(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _from = configuration["Smtp:From"] ?? string.Empty;
        _webRootPath = environment.WebRootPath;
        _client = new SmtpClient
        {
            Host = configuration["Smtp:Host"] ?? "smtp.gmail.com",
            Port = int.TryParse(configuration["Smtp:Port"], out var port) ? port : 587,
            EnableSsl = true,
            Credentials = new NetworkCredential(
                configuration["Smtp:Username"],
                configuration["Smtp:Password"])
        };
    }

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var mailMessage = new MailMessage
        {
            From = new MailAddress(_from),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true
        };
        mailMessage.To.Add(email);

        await _client.SendMailAsync(mailMessage);
    }
}
