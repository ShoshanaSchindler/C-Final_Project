namespace GatherUp.Core.Interfaces
{
    // ממשק שמנהל האירוע יכול לממש כדי לקבל התראות
    public interface IManagerEventNotifications
    {
        void OnAttendanceConfirmed(int participantId, bool isAttending);
        void OnPaymentReceived(int participantId, decimal amount);
        void OnPollAnswerSubmitted(int pollId, int questionId, int participantId);
    }

    // ממשק שמשתתף יכול לממש כדי לקבל התראות
    public interface IParticipantEventNotifications
    {
        void OnPollCreated(int pollId, string pollName);
        void OnEventDetailsChanged(int eventId, string whatChanged);
    }
}
