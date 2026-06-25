namespace GatherUp.Core.DO
{
    public class Participant : Person
    {
        public string Password { get; set; } = string.Empty;
        public bool? IsAttending { get; set; }
        public bool HasPaid { get; set; }
        public decimal AmountContributed { get; set; }
        public List<MailingPreference> Preferences { get; set; } = new();
        public List<ParticipantNotificationType> NotificationSubscriptions { get; set; } = new();

        public Participant() { }
    }
}
