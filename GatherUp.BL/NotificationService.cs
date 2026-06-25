using GatherUp.Core.DO;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    // מחלקה זו נרשמת לאירועים של שאר השירותים ושולחת מיילים לפי העדפות
    public class NotificationService
    {
        private readonly IRepository<Participant> _participants;
        private readonly IRepository<EventManager> _managers;
        private readonly IRepository<Event> _events;
        private readonly IEmailService _emailService;

        public NotificationService(
            IRepository<Participant> participants,
            IRepository<EventManager> managers,
            IRepository<Event> events,
            IEmailService emailService)
        {
            _participants = participants;
            _managers = managers;
            _events = events;
            _emailService = emailService;
        }

        // רישום לכל האירועים של שאר השירותים
        public void SubscribeTo(ParticipantService participantService, FinanceService financeService, PollService pollService)
        {
            participantService.AttendanceChanged += OnAttendanceChanged;
            financeService.PaymentReceived += OnPaymentReceived;
            pollService.PollCreated += OnPollCreated;
            pollService.PollAnswerSubmitted += OnPollAnswerSubmitted;
        }

        // מנהל ביקש לדעת על אישורי הגעה
        private void OnAttendanceChanged(int participantId, bool isAttending)
        {
            var p = _participants.GetById(participantId);
            string status = isAttending ? "אישר הגעה" : "דחה הגעה";

            _managers.GetAll()
                .Where(m => m.NotificationSubscriptions.Contains(ManagerNotificationType.AttendanceConfirmed))
                .ToList()
                .ForEach(m => _emailService.Send(m.Email, "עדכון אישור הגעה", $"{p?.Name} {status}"));
        }

        // מנהל ביקש לדעת על תשלומים
        private void OnPaymentReceived(int participantId, decimal amount)
        {
            var p = _participants.GetById(participantId);

            _managers.GetAll()
                .Where(m => m.NotificationSubscriptions.Contains(ManagerNotificationType.PaymentReceived))
                .ToList()
                .ForEach(m => _emailService.Send(m.Email, "עדכון תשלום", $"{p?.Name} שילם {amount} ₪"));
        }

        // משתתפים שביקשו לדעת על סקר חדש
        private void OnPollCreated(int pollId, string pollName)
        {
            _participants.GetAll()
                .Where(p => p.NotificationSubscriptions.Contains(ParticipantNotificationType.PollCreated))
                .ToList()
                .ForEach(p => _emailService.Send(p.Email, "סקר חדש נוצר", $"סקר חדש: {pollName}. אנא מלא/י."));
        }

        // מנהל ביקש לדעת על הצבעות בסקר
        private void OnPollAnswerSubmitted(int pollId, int questionId, int participantId)
        {
            var p = _participants.GetById(participantId);

            _managers.GetAll()
                .Where(m => m.NotificationSubscriptions.Contains(ManagerNotificationType.PollAnswerSubmitted))
                .ToList()
                .ForEach(m => _emailService.Send(m.Email, "הצבעה חדשה בסקר", $"{p?.Name} הצביע בסקר {pollId}"));
        }

        // שליחת הודעה ל-כל משתתפי אירוע על שינוי פרטים
        public void NotifyEventChanged(int eventId, string whatChanged)
        {
            var ev = _events.GetById(eventId) ?? throw new KeyNotFoundException($"Event {eventId} not found.");

            _participants.GetAll()
                .Where(p => ev.ParticipantIds.Contains(p.Id) &&
                            p.NotificationSubscriptions.Contains(ParticipantNotificationType.EventDetailsChanged))
                .ToList()
                .ForEach(p => _emailService.Send(p.Email, "עדכון פרטי אירוע", $"השתנה: {whatChanged}"));
        }
    }
}
