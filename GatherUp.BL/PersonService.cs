using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    public class PersonService
    {
        private readonly IRepository<EventManager> _managers;
        private readonly IRepository<EventHost> _hosts;
        private readonly IRepository<Participant> _participants;

        public PersonService(IRepository<EventManager> managers, IRepository<EventHost> hosts, IRepository<Participant> participants)
        {
            _managers = managers;
            _hosts = hosts;
            _participants = participants;
        }

        public EventManager Register(string name, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email)) throw new ValidationException("Email is required.");
            if (string.IsNullOrWhiteSpace(password)) throw new ValidationException("Password is required.");
            if (_managers.GetAll().Any(m => m.Email == email))
                throw new ValidationException("A user with this email already exists.");
            int newId = _managers.GetAll().Any() ? _managers.GetAll().Max(m => m.Id) + 1 : 1;
            var manager = new EventManager { Id = newId, Name = name, Email = email, Password = password };
            _managers.Add(manager);
            return manager;
        }

        // TODO: בסביבת ייצור יש להשתמש ב-BCrypt/Argon2 לאחסון סיסמאות מוצפנות
        public EventManager? TryLoginManager(string email, string password) =>
            _managers.GetAll().FirstOrDefault(m => m.Email == email && m.Password == password);

        public Participant? TryLoginParticipant(string email, string password) =>
            _participants.GetAll().FirstOrDefault(p => p.Email == email && p.Password == password);

        public EventManager? Login(string email, string password)
        {
            var manager = _managers.GetAll().FirstOrDefault(m => m.Email == email && m.Password == password);
            return manager ?? throw new UnauthorizedException();
        }

        public EventManager GetManagerById(int id) =>
            _managers.GetById(id) ?? throw new NotFoundException("EventManager", id);

        public IEnumerable<EventManager> GetAllManagers() => _managers.GetAll();

        public void UpdateManager(EventManager manager)
        {
            _ = _managers.GetById(manager.Id) ?? throw new NotFoundException("EventManager", manager.Id);
            _managers.Update(manager);
        }
    }
}
