
namespace GatherUp.Core.DO
{
    public enum MailingPreference
    {
        Email,
        SMS,
        WhatsApp
    }

    public enum ParticipantNotificationType
    {
        PollCreated,
        EventDetailsChanged
    }

    public enum ManagerNotificationType
    {
        AttendanceConfirmed,
        PaymentReceived,
        PollAnswerSubmitted
    }
}