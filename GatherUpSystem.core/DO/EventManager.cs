namespace GatherUp.Core.DO
{
    public class EventManager : Person
    {
        // סיסמה = ת.ז., שם משתמש = מייל
        public string Password { get; set; } = string.Empty;
        public List<ManagerNotificationType> NotificationSubscriptions { get; set; } = new();

        public EventManager() { }
    }
}
