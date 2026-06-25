namespace GatherUp.Core.Interfaces
{
    public interface IEmailService
    {
        void Send(string toEmail, string subject, string body);
        Task SendAsync(string toEmail, string subject, string body);
    }
}
