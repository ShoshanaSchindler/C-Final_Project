using GatherUp.Core.DO;
using GatherUp.Core.Interfaces;

namespace Infrastructure.GatherUp.Data
{
    public static class Initialize
    {
        // ──────────────── Memory seed (שלב א') ────────────────

        public static void SeedParticipants(IRepository<Participant> participants)
        {
            participants.Add(new Participant { Id = 1, Name = "Sara Cohen", Email = "malkamaryles@gmail.com", IsAttending = null, HasPaid = false, AmountContributed = 0, Preferences = new() { MailingPreference.Email } });
            participants.Add(new Participant { Id = 2, Name = "Leah Levi", Email = "shoshana.2085@gmail.com", IsAttending = true, HasPaid = true, AmountContributed = 120, Preferences = new() { MailingPreference.Email, MailingPreference.WhatsApp } });
        }

        public static void SeedPeople(IRepository<EventManager> managers, IRepository<EventHost> hosts)
        {
            managers.Add(new EventManager { Id = 1, Name = "Miriam Manager", Email = "malkamaryles@gmail.com" });
            hosts.Add(new EventHost { Id = 1, Name = "Rachel Host", Email = "shoshana.2085@gmail.com" });
        }

        public static void SeedPolls(IRepository<Poll> polls)
        {
            polls.Add(new Poll
            {
                Id = 1,
                Name = "Initial Details Poll",
                Description = "Poll for choosing date and location",
                Questions = new()
                {
                    new PollQuestion { Id = 1, QuestionText = "Which date do you prefer?", Options = new() { "Sunday", "Monday", "Tuesday" } },
                    new PollQuestion { Id = 2, QuestionText = "Which location do you prefer?", Options = new() { "Jerusalem", "Bnei Brak", "Beit Shemesh" } }
                }
            });
            polls.Add(new Poll
            {
                Id = 2,
                Name = "Follow Up Poll",
                Description = "Poll for final event details",
                Questions = new()
                {
                    new PollQuestion { Id = 3, QuestionText = "Do you need transportation?", Options = new() { "Yes", "No" } }
                }
            });
        }

        public static void SeedVendors(IRepository<VendorAllocation> vendors)
        {
            vendors.Add(new VendorAllocation { Id = 1, Name = "Hall Rental", AmountOwed = 2500, HasReceipt = false });
        }

        public static void SeedEvents(IRepository<Event> events)
        {
            events.Add(new Event
            {
                Id = 1,
                Name = "GatherUp Opening Event",
                Date = DateTime.Today.AddDays(30),
                Location = "Jerusalem",
                EventManagerId = 1,
                EventHostId = 1,
                ParticipantIds = new() { 1, 2 },
                VendorAllocationIds = new() { 1 },
                PollIds = new() { 1, 2 }
            });
        }
    }
}
