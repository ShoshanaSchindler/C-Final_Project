using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    public class ParticipantService
    {
        private readonly IRepository<Participant> _participants;
        private readonly IRepository<Event> _events;
        private readonly IEmailService _emailService;

        public event Action<int, bool>? AttendanceChanged;

        public ParticipantService(
            IRepository<Participant> participants,
            IRepository<Event> events,
            IEmailService emailService)
        {
            _participants = participants;
            _events = events;
            _emailService = emailService;
        }

        public void AddParticipantToEvent(int eventId, Participant participant)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            
            // ייצור Id אוטומטי אם לא סופק
            if (participant.Id == 0)
            {
                var all = _participants.GetAll();
                participant.Id = all.Any() ? all.Max(p => p.Id) + 1 : 1;
            }

            if (ev.ParticipantIds.Contains(participant.Id))
                throw new ValidationException($"Participant {participant.Id} is already in event {eventId}.");
            _participants.Add(participant);
            ev.ParticipantIds.Add(participant.Id);
            _events.Update(ev);
            try
            {
                _emailService.Send(
                    participant.Email,
                    $"נרשמת לאירוע: {ev.Name}",
                    $"שלום {participant.Name},\nנרשמת בהצלחה לאירוע \"{ev.Name}\" שיתקיים בתאריך {ev.Date:dd/MM/yyyy} במיקום {ev.Location}.\nנתראה שם!");
                Console.WriteLine($"[EMAIL] נשלח בהצלחה אל: {participant.Email}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR] {ex.Message}");
            }
        }

        public void ConfirmAttendance(int participantId, bool isAttending)
        {
            var p = _participants.GetById(participantId) ?? throw new NotFoundException("Participant", participantId);
            p.IsAttending = isAttending;
            _participants.Update(p);
            AttendanceChanged?.Invoke(participantId, isAttending);
        }

        public void SendPendingInvitations(int eventId, string eventLink)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            var pending = _participants.GetAll()
                .Where(p => ev.ParticipantIds.Contains(p.Id) && p.IsAttending == null);
            foreach (var p in pending)
                _emailService.Send(p.Email, "הזמנה לאירוע", $"לאישור הגעה: {eventLink}");
        }

        public IEnumerable<Participant> GetEventParticipants(int eventId)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            return _participants.GetAll().Where(p => ev.ParticipantIds.Contains(p.Id));
        }

        public Participant GetById(int id) =>
            _participants.GetById(id) ?? throw new NotFoundException("Participant", id);

        public void Update(Participant participant)
        {
            _ = _participants.GetById(participant.Id) ?? throw new NotFoundException("Participant", participant.Id);
            _participants.Update(participant);
        }
    }
}
