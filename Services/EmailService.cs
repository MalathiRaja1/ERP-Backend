using SendGrid;
using SendGrid.Helpers.Mail;

namespace ERP.Api.Services;

public interface IEmailService
{
    Task SendAsync(string toEmail, string toName, string subject, string htmlBody);
}

public class SendGridEmailService : IEmailService
{
    private readonly ISendGridClient _client;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(IConfiguration config, ILogger<SendGridEmailService> logger)
    {
        var apiKey = config["SendGrid:ApiKey"];
        _client = new SendGridClient(apiKey);
        _fromEmail = config["SendGrid:FromEmail"] ?? "no-reply@example.com";
        _fromName = config["SendGrid:FromName"] ?? "ERP System";
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
    {
        try
        {
            var from = new EmailAddress(_fromEmail, _fromName);
            var to = new EmailAddress(toEmail, toName);
            var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent: null, htmlBody);
            var response = await _client.SendEmailAsync(msg);

            if ((int)response.StatusCode >= 400)
            {
                var body = await response.Body.ReadAsStringAsync();
                _logger.LogWarning("SendGrid returned {Status} sending to {Email}: {Body}", response.StatusCode, toEmail, body);
            }
        }
        catch (Exception ex)
        {
            // Email failures should never break the underlying business action (e.g. approving leave).
            // Log and swallow — the caller's main operation has already succeeded by the time we send.
            _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
        }
    }
}
