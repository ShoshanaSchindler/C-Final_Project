using GatherUp.Core.DO;
using Infrastructure.GatherUp.XML;

string xmlFolder = args.Length > 0 ? args[0] : "Data/XML";
Directory.CreateDirectory(xmlFolder);

var managers = new XmlRepository<EventManager>(xmlFolder);
managers.Add(new EventManager { Id = 1, Name = "Miriam Manager", Email = "miriam@gatherup.com", Password = "pass1234" });
managers.Add(new EventManager { Id = 2, Name = "Shoshana Admin", Email = "shoshana@gatherup.com", Password = "pass5678" });

var hosts = new XmlRepository<EventHost>(xmlFolder);
hosts.Add(new EventHost { Id = 1, Name = "Rachel Host", Email = "rachel@gatherup.com" });

var participants = new XmlRepository<Participant>(xmlFolder);
participants.Add(new Participant { Id = 1, Name = "Sara Cohen", Email = "sara@example.com", IsAttending = null, HasPaid = false, AmountContributed = 0 });
participants.Add(new Participant { Id = 2, Name = "Leah Levi", Email = "leah@example.com", IsAttending = true, HasPaid = true, AmountContributed = 150 });
participants.Add(new Participant { Id = 3, Name = "Miriam Manager", Email = "miriam@gatherup.com", IsAttending = true, HasPaid = false, AmountContributed = 0 });

var vendors = new XmlRepository<VendorAllocation>(xmlFolder);
vendors.Add(new VendorAllocation { Id = 1, Name = "Jerusalem Hall Rental", AmountOwed = 3500, HasReceipt = false });
vendors.Add(new VendorAllocation { Id = 2, Name = "Tel Aviv Catering", AmountOwed = 1800, HasReceipt = false });

var polls = new XmlRepository<Poll>(xmlFolder);
polls.Add(new Poll
{
    Id = 1, Name = "Opening Gala Preferences", Description = "Vote on event details",
    ClosingDate = new DateTime(2025, 8, 1),
    Questions = new()
    {
        new PollQuestion { Id = 1, QuestionText = "Which menu do you prefer?", Options = new() { "Meat", "Fish", "Vegetarian" } },
        new PollQuestion { Id = 2, QuestionText = "Do you need parking?", Options = new() { "Yes", "No" } }
    }
});
polls.Add(new Poll
{
    Id = 2, Name = "Summer Reunion Poll", Description = "Final details",
    ClosingDate = new DateTime(2025, 9, 1),
    Questions = new()
    {
        new PollQuestion { Id = 1, QuestionText = "Preferred start time?", Options = new() { "17:00", "18:00", "19:00" } },
        new PollQuestion { Id = 2, QuestionText = "Do you need transportation?", Options = new() { "Yes", "No" } }
    }
});

var events = new XmlRepository<Event>(xmlFolder);
events.Add(new Event
{
    Id = 1, Name = "GatherUp Opening Gala", Date = new DateTime(2025, 8, 15, 18, 0, 0),
    Location = "Jerusalem Grand Hall", EventManagerId = 1, EventHostId = 1,
    ParticipantIds = new() { 1, 2 }, VendorAllocationIds = new() { 1 }, PollIds = new() { 1 }
});
events.Add(new Event
{
    Id = 2, Name = "Summer Reunion", Date = new DateTime(2025, 9, 20, 17, 0, 0),
    Location = "Tel Aviv Beach", EventManagerId = 2, EventHostId = 1,
    ParticipantIds = new() { 3 }, VendorAllocationIds = new() { 2 }, PollIds = new() { 2 }
});

Console.WriteLine($"✅ Seed data created in: {Path.GetFullPath(xmlFolder)}");
