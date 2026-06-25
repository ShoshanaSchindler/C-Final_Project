using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    public class EventService
    {
        private readonly IRepository<Event> _events;
        private readonly IRepository<EventManager> _managers;
        private readonly IRepository<EventHost> _hosts;

        public EventService(
            IRepository<Event> events,
            IRepository<EventManager> managers,
            IRepository<EventHost> hosts)
        {
            _events = events;
            _managers = managers;
            _hosts = hosts;
        }

        public Event CreateEvent(Event ev)
        {
            if (string.IsNullOrWhiteSpace(ev.Name)) throw new ValidationException("Event name is required.");
            _ = _managers.GetById(ev.EventManagerId) ?? throw new NotFoundException("EventManager", ev.EventManagerId);
            int newId = _events.GetAll().Any() ? _events.GetAll().Max(e => e.Id) + 1 : 1;
            ev.Id = newId;
            _events.Add(ev);
            return ev;
        }

        public Event GetById(int id) =>
            _events.GetById(id) ?? throw new NotFoundException("Event", id);

        public IEnumerable<Event> GetAll() => _events.GetAll();

        public IEnumerable<Event> GetByManager(int managerId) =>
            _events.GetAll().Where(e => e.EventManagerId == managerId);

        public IEnumerable<Event> GetByParticipant(int participantId) =>
            _events.GetAll().Where(e => e.ParticipantIds.Contains(participantId));

        public IEnumerable<Event> GetByHost(int hostId) =>
            _events.GetAll().Where(e => e.EventHostId == hostId);

        public void UpdateEvent(int requesterId, Event updated)
        {
            var existing = _events.GetById(updated.Id) ?? throw new NotFoundException("Event", updated.Id);
            if (existing.EventManagerId != requesterId)
                throw new ForbiddenException("Only the event manager can edit this event.");
            _events.Update(updated);
        }

        public bool IsManager(int eventId, int userId)
        {
            var ev = _events.GetById(eventId);
            return ev?.EventManagerId == userId;
        }
    }
}
