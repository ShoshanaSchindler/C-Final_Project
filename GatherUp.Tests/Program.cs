using GatherUp.BL;
using GatherUp.Core.DO;
using GatherUp.Core.Interfaces;
using Infrastructure.GatherUp.Data;
using Infrastructure.GatherUp.Services;
using Infrastructure.GatherUp.XML;

// ── הגדרת תיקיות ──────────────────────────────────────────────
string baseDir = AppContext.BaseDirectory;
string xmlFolder = Path.Combine(baseDir, "XML");
string receiptsFolder = Path.Combine(xmlFolder, "Receipts");
string emailLogFolder = Path.Combine(baseDir, "EmailLogs");

// ── ניקוי XML קודם לפני seed טרי ─────────────────────────────
if (Directory.Exists(xmlFolder))
    foreach (var f in Directory.GetFiles(xmlFolder, "*.xml"))
        File.Delete(f);

// ── שלב 1: הקמת ריפוזיטורי XML (שכבת Infrastructure) ─────────
IRepository<Participant>      participantRepo = new XmlRepository<Participant>(xmlFolder);
IRepository<EventManager>     managerRepo     = new XmlRepository<EventManager>(xmlFolder);
IRepository<EventHost>        hostRepo        = new XmlRepository<EventHost>(xmlFolder);
IRepository<Poll>             pollRepo        = new XmlRepository<Poll>(xmlFolder);
IRepository<VendorAllocation> vendorRepo      = new XmlRepository<VendorAllocation>(xmlFolder);
IRepository<Event>            eventRepo       = new XmlRepository<Event>(xmlFolder);
IRepository<ReceiptDetails>   receiptRepo     = new ReceiptXmlRepository(xmlFolder, receiptsFolder);

// ── שלב 2: seed נתונים ראשוניים ───────────────────────────────
Initialize.SeedParticipants(participantRepo);
Initialize.SeedPeople(managerRepo, hostRepo);
Initialize.SeedPolls(pollRepo);
Initialize.SeedVendors(vendorRepo);
Initialize.SeedEvents(eventRepo);

// הוספת מנוי להתראות על המנהל
var mgr = managerRepo.GetById(1)!;
mgr.Password = "123456789"; // ת.ז. כסיסמה
mgr.NotificationSubscriptions = new()
{
    ManagerNotificationType.AttendanceConfirmed,
    ManagerNotificationType.PaymentReceived,
    ManagerNotificationType.PollAnswerSubmitted
};
managerRepo.Update(mgr);

// הוספת מנוי להתראות על משתתף 1
var p1 = participantRepo.GetById(1)!;
p1.NotificationSubscriptions = new() { ParticipantNotificationType.PollCreated, ParticipantNotificationType.EventDetailsChanged };
participantRepo.Update(p1);

// ── שלב 3: הקמת שירותי BL עם הזרקת תלויות ────────────────────
IEmailService emailService = new FileEmailService(emailLogFolder, useFileLog: true);

var participantService = new ParticipantService(participantRepo, eventRepo, emailService);
var financeService     = new FinanceService(participantRepo, vendorRepo, eventRepo, receiptRepo, hostRepo, emailService);
var pollService        = new PollService(pollRepo, eventRepo, participantRepo, emailService);
var notificationService = new NotificationService(participantRepo, managerRepo, eventRepo, emailService);

// רישום NotificationService לכל האירועים
notificationService.SubscribeTo(participantService, financeService, pollService);

Console.WriteLine("=== GatherUp BL Simulation ===\n");

// ══════════════════════════════════════════════════════════════
// מסך כניסה - התחברות מנהל (שם = מייל, סיסמה = ת.ז.)
// ══════════════════════════════════════════════════════════════
Console.WriteLine("── [מסך כניסה] מנהל מתחבר עם מייל וסיסמה ──");
var loggedInManager = managerRepo.GetAll()
    .FirstOrDefault(m => m.Email == "malkamaryles@gmail.com" && m.Password == "123456789");
Console.WriteLine(loggedInManager != null ? $"כניסה בוצעה: {loggedInManager.Name}" : "כניסה נכשלה");

// ══════════════════════════════════════════════════════════════
// מסך אירועים - הצגת האירועים של המנהל
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך אירועים] אירועים בניהול המשתמש ──");
var myEvents = eventRepo.GetAll().Where(e => e.EventManagerId == loggedInManager!.Id);
foreach (var ev in myEvents)
    Console.WriteLine($"  אירוע #{ev.Id}: {ev.Name} | {ev.Date:dd/MM/yyyy} | {ev.Location}");

// ══════════════════════════════════════════════════════════════
// לחיצה על אירוע → הוספת משתתף חדש
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך ניהול אירוע] לחיצה על 'הוסף משתתף' ──");
var newParticipant = new Participant
{
    Id = 3, Name = "Chani Klein", Email = "chani.klein@example.com",
    IsAttending = null, HasPaid = false, AmountContributed = 0,
    Preferences = new() { MailingPreference.Email },
    NotificationSubscriptions = new() { ParticipantNotificationType.PollCreated }
};
participantService.AddParticipantToEvent(1, newParticipant);
Console.WriteLine($"נוסף: {newParticipant.Name}");

// ══════════════════════════════════════════════════════════════
// לחיצה על 'שלח הזמנות' - לכל מי שטרם השיב
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך ניהול אירוע] לחיצה על 'שלח הזמנות' ──");
participantService.SendPendingInvitations(1, "https://gatherup.app/rsvp/1");

// ══════════════════════════════════════════════════════════════
// לחיצה על 'אשר הגעה' על ידי משתתף → EVENT מופעל → מנהל מקבל מייל
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך משתתף] לחיצה על 'אשר הגעה' ──");
participantService.ConfirmAttendance(1, true);
// → AttendanceChanged event → NotificationService → מייל למנהל

// ══════════════════════════════════════════════════════════════
// לחיצה על 'תשלום' - רישום תשלום משתתף → EVENT → מייל למנהל
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך משתתף] לחיצה על 'אשר תשלום' ──");
financeService.RegisterPayment(2, 150);
// → PaymentReceived event → NotificationService → מייל למנהל

// ══════════════════════════════════════════════════════════════
// לחיצה על 'שלח תזכורת תשלום' למי שלא שילם
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך כספים] לחיצה על 'שלח תזכורת תשלום' ──");
financeService.SendPaymentReminders(1, "בנק הפועלים | חשבון 123456 | סניף 600");

// ══════════════════════════════════════════════════════════════
// לחיצה על 'הוסף חוב ספק'
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך ספקים] לחיצה על 'הוסף חוב ספק' + צירוף קבלות ──");
financeService.AddVendorDebt(1, 500, new ReceiptDetails(1, "RCP-001", 500, DateTime.Today, "receipt1.pdf"));
financeService.AddVendorDebt(1, 300, new ReceiptDetails(2, "RCP-002", 300, DateTime.Today.AddDays(-3), "receipt2.pdf"));
Console.WriteLine("נוסף חוב ספק עם 2 קבלות");

// ══════════════════════════════════════════════════════════════
// SelectMany - דוח קבלות מכל הספקים, ממוין לפי תאריך יורד - דרישה 4b
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך דוח פיננסי] שיטוח קבלות כל הספקים (SelectMany) ──");
foreach (var (receiptNum, amount) in financeService.GetAllVendorReceiptsSorted(1))
    Console.WriteLine($"  קבלה {receiptNum}: {amount} ₪");

// ══════════════════════════════════════════════════════════════
// לחיצה על 'סיכום כספי' - מציג תקציב דינמי
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך כספים] לחיצה על 'סיכום מצב חשבון' ──");
var summary = financeService.GetFinancialSummary(1);
Console.WriteLine("  תשלומים שנכנסו:");
foreach (var (participant, amount) in summary.Payments)
    Console.WriteLine($"    {participant.Name}: {amount} ₪");
Console.WriteLine("  חובות לספקים:");
foreach (var (vendor, amount) in summary.VendorDebts)
    Console.WriteLine($"    {vendor.Name}: {amount} ₪");
Console.WriteLine($"  יתרה: {summary.Balance} ₪");

// ══════════════════════════════════════════════════════════════
// לחיצה על 'צור סקר חדש' → EVENT → מיילים למשתתפים שנרשמו
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך סקרים] לחיצה על 'צור סקר חדש' ──");
pollService.CreatePoll(1, "סקר מיקום", DateTime.Now.AddDays(7), new[]
{
    ("באיזו עיר מועדף לקיים?", new List<string> { "ירושלים", "תל אביב", "בני ברק" }),
    ("איזה יום בשבוע?",        new List<string> { "ראשון", "שני", "שלישי" })
});
// → PollCreated event → NotificationService → מיילים למי שנרשם

// ══════════════════════════════════════════════════════════════
// לחיצה על 'הצבע' בסקר → EVENT → מייל למנהל
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך סקר] לחיצה על 'הצבע' ──");
var newPollId = pollRepo.GetAll().Max(p => p.Id);
pollService.SubmitVote(newPollId, 1, 2, "ירושלים");
pollService.SubmitVote(newPollId, 1, 3, "בני ברק");
pollService.SubmitVote(newPollId, 1, 2, "תל אביב"); // שינוי הצבעה קיימת

// ══════════════════════════════════════════════════════════════
// לחיצה על 'תוצאות סקר' - ניתוח באחוזים
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך תוצאות] לחיצה על 'הצג תוצאות' ──");
var results = pollService.GetPollResults(newPollId);
Console.WriteLine($"  סקר: {results.Poll.Name}");
foreach (var qr in results.QuestionsResults)
{
    Console.WriteLine($"  שאלה: {qr.Question.QuestionText}");
    foreach (var (option, count, pct) in qr.Breakdown)
        Console.WriteLine($"    {option}: {count} קולות ({pct}%)");
}

// ══════════════════════════════════════════════════════════════
// שינוי פרטי אירוע → התראה למשתתפים שנרשמו
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך עריכת אירוע] שמירת שינוי מיקום ──");
var eventToUpdate = eventRepo.GetById(1)!;
eventToUpdate.Location = "בני ברק";
eventRepo.Update(eventToUpdate);
notificationService.NotifyEventChanged(1, $"המיקום שונה ל-{eventToUpdate.Location}");

// ══════════════════════════════════════════════════════════════
// הצגת כל משתתפי האירוע
// ══════════════════════════════════════════════════════════════
Console.WriteLine("\n── [מסך ניהול אירוע] רשימת משתתפים ──");
foreach (var p in participantService.GetEventParticipants(1))
    Console.WriteLine($"  {p.Name} | שילם: {p.HasPaid} | אישר: {p.IsAttending}");

Console.WriteLine($"\nקבצי XML נשמרו ב: {xmlFolder}");
Console.WriteLine($"לוג מיילים ב: {Path.Combine(emailLogFolder, "emails.log")}");
