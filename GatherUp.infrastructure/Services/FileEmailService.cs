using GatherUp.Core.Interfaces;
using MailKit.Net.Smtp;
using MimeKit;

namespace Infrastructure.GatherUp.Services
{
    public class FileEmailService : IEmailService
    {
        private readonly string? _fromEmail;
        private readonly string? _appPassword;
        private readonly string? _logFolder;

        // קונסטרקטור לשליחת מייל אמיתית דרך SMTP
        public FileEmailService(string fromEmail, string appPassword)
        {
            _fromEmail   = fromEmail;
            _appPassword = appPassword;
            _logFolder   = null;
        }

        // קונסטרקטור לשמירה בקובץ לוג (לצורך בדיקות וסימולציה)
        public FileEmailService(string logFolder, bool useFileLog)
        {
            _logFolder   = logFolder;
            _fromEmail   = null;
            _appPassword = null;
            Directory.CreateDirectory(logFolder);
        }

        public void Send(string toEmail, string subject, string body)
        {
            if (_logFolder != null)
            {
                // מצב לוג — שומר לקובץ במקום לשלוח
                string logPath = Path.Combine(_logFolder, "emails.log");
                string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] To: {toEmail} | Subject: {subject} | Body: {body}{Environment.NewLine}";
                File.AppendAllText(logPath, entry);
                Console.WriteLine($"  [EMAIL LOG] To: {toEmail} | Subject: {subject}");
                return;
            }

            // מצב SMTP — שליחה אמיתית
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(_fromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient();
            client.Connect("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
            client.Authenticate(_fromEmail!, _appPassword!);
            client.Send(message);
            client.Disconnect(true);
        }

        public async Task SendAsync(string toEmail, string subject, string body)
        {
            if (_logFolder != null)
            {
                string logPath = Path.Combine(_logFolder, "emails.log");
                string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] To: {toEmail} | Subject: {subject} | Body: {body}{Environment.NewLine}";
                await File.AppendAllTextAsync(logPath, entry);
                Console.WriteLine($"  [EMAIL LOG] To: {toEmail} | Subject: {subject}");
                return;
            }

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(_fromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient();
            await client.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_fromEmail!, _appPassword!);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
