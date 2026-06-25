# הסבר מלא על הפרויקט GatherUp

## 1. מה הפרויקט עושה

GatherUp היא מערכת Backend (Web API) לניהול אירועים קבוצתיים.
המערכת מאפשרת:
- יצירת אירוע וניהולו
- הזמנת משתתפים ומעקב אחרי אישורי הגעה
- גביית תשלומים ומעקב כספי מול ספקים
- יצירת סקרים והצבעות לקבלת החלטות משותפת
- שליחת התראות אוטומטיות במייל

---

## 2. מבנה הפרויקט (ארכיטקטורה בשכבות)

```
┌─────────────────────────────────────────────┐
│           GatherUp.API                       │  ← שכבת ה-API (Controllers + HTML)
├─────────────────────────────────────────────┤
│           GatherUp.BL                        │  ← שכבת הלוגיקה העסקית (Services)
├─────────────────────────────────────────────┤
│           GatherUp.Infrastructure            │  ← שכבת הנתונים (XML + Email)
├─────────────────────────────────────────────┤
│           GatherUpSystem.core                │  ← שכבת הליבה (מודלים + ממשקים)
└─────────────────────────────────────────────┘
```

**עיקרון:** כל שכבה מכירה רק את מה שמתחתיה.
- ה-API לא יודע איך שומרים ב-XML
- ה-BL לא יודע שיש HTTP
- זה נקרא Separation of Concerns (הפרדת אחריות)

---

## 3. שכבת Core — המודלים (הישויות)

### Person (מחלקה מופשטת — Abstract Class)

```csharp
public abstract class Person : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
}
```
- הבסיס של כל אדם במערכת
- `abstract` = אי אפשר ליצור Person ישירות, רק לרשת ממנו
- מממש את `IEntity` (ממשק שדורש Id)

### שלושה סוגי אנשים יורשים מ-Person:

**EventManager (מנהל אירוע):**
```csharp
public class EventManager : Person
{
    public string Password { get; set; }
    public List<ManagerNotificationType> NotificationSubscriptions { get; set; }
}
```
- יכול ליצור אירועים, להוסיף משתתפים, ליצור סקרים
- יכול לבחור על מה לקבל התראות (תשלום/הגעה/הצבעה)

**EventHost (בעל האירוע):**
```csharp
public class EventHost : Person { }
```
- האדם שעבורו מופק האירוע (כלה, בעלת יומולדת)
- לא מעורב בניהול ובתשלומים

**Participant (משתתף):**
```csharp
public class Participant : Person
{
    public bool? IsAttending { get; set; }       // null=ממתין, true=מגיע, false=לא
    public bool HasPaid { get; set; }            // האם שילם
    public decimal AmountContributed { get; set; } // כמה שילם
    public List<MailingPreference> Preferences { get; set; }
    public List<ParticipantNotificationType> NotificationSubscriptions { get; set; }
}
```

### Event (אירוע)
```csharp
public class Event : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public DateTime Date { get; set; }
    public string Location { get; set; }
    public int EventManagerId { get; set; }        // מי מנהל
    public int EventHostId { get; set; }           // מי בעל האירוע
    public List<int> ParticipantIds { get; set; }      // מזהי משתתפים
    public List<int> VendorAllocationIds { get; set; } // מזהי ספקים
    public List<int> PollIds { get; set; }             // מזהי סקרים
}
```
- מחזיק רשימות של מזהים (IDs) שמקשרים לישויות אחרות

### Poll + PollQuestion (סקר)
```csharp
public class Poll : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public DateTime? ClosingDate { get; set; }  // מתי נסגר
    public List<PollQuestion> Questions { get; set; }
}

public class PollQuestion : IEntity
{
    public int Id { get; set; }
    public string QuestionText { get; set; }     // "באיזו עיר?"
    public List<string> Options { get; set; }    // ["ירושלים","תל אביב"]  ← רשימה גנרית
    public List<Answer> Answers { get; set; }    // מי הצביע מה
}
```
- `Options` היא רשימה גנרית של אפשרויות (string)
- `Answers` שומר את הבחירה של כל משתתף
- אם משתתף מצביע שוב — הבחירה הקודמת מתעדכנת (לא נוספת)

### VendorAllocation (ספק)
```csharp
public class VendorAllocation : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal AmountOwed { get; set; }  // כמה חייבים לו
    public bool HasReceipt { get; set; }
    public List<ReceiptDetails> Receipts { get; set; }
}
```

### ReceiptDetails (קבלה — Record)
```csharp
public record ReceiptDetails : IEntity
{
    public int Id { get; set; }
    public string ReceiptNumber { get; init; }  // init = ניתן לקבוע רק ביצירה
    public decimal Amount { get; init; }
    public DateTime Date { get; init; }
    public string FilePath { get; init; }
}
```
- `record` = רשומה קפואה (Immutable) — לא ניתנת לשינוי אחרי יצירה
- `init` = אפשר לתת ערך רק בזמן אתחול האובייקט
- משמעות: קבלה היא מסמך רשמי שאסור לערוך או למחוק

---

## 4. שכבת Core — הממשקים (Interfaces)

### IEntity
```csharp
public interface IEntity
{
    int Id { get; set; }
}
```
- כל ישות במערכת חייבת מזהה ייחודי

### IRepository<T> — מחסן נתונים גנרי
```csharp
public interface IRepository<T> where T : class, IEntity
{
    T? GetById(int id);
    IEnumerable<T> GetAll();
    void Add(T entity);
    void Update(T entity);
    void Delete(int id);
}
```
- ממשק גנרי = קוד אחד שעובד עם כל סוג ישות
- `where T : class, IEntity` = אילוץ: T חייב להיות class שמממש IEntity
- מאפשר להחליף מימוש (XML/Database/Memory) בלי לשנות את ה-BL

### IEmailService
```csharp
public interface IEmailService
{
    void Send(string toEmail, string subject, string body);
    Task SendAsync(string toEmail, string subject, string body);
}
```

---

## 5. שכבת Infrastructure — המימוש

### XmlRepository<T> — שמירה בקבצי XML
```csharp
public class XmlRepository<T> : IRepository<T> where T : class, IEntity, new()
{
    protected readonly string _filePath;
    private readonly object _lock = new();  // מנעול thread-safety

    public virtual void Add(T entity)
    {
        lock (_lock)
        {
            var list = ReadAll();   // קורא את כל הרשומות מ-XML
            list.Add(entity);      // מוסיף
            WriteAll(list);        // שומר הכל בחזרה
        }
    }
}
```

**מה קורה:**
- כל סוג ישות נשמר בקובץ XML נפרד (Event.xml, Participant.xml)
- `lock` = מנעול שמונע שני threads לגשת לקובץ בו-זמנית
- `virtual` = מאפשר לקלאס יורש לדרוס (override)
- `new()` = אילוץ שדורש constructor ריק (בשביל XML Serialization)

### ReceiptXmlRepository — קבלות (לא ניתנות לשינוי)
```csharp
public class ReceiptXmlRepository : XmlRepository<ReceiptDetails>
{
    public override void Update(ReceiptDetails entity) =>
        throw new InvalidOperationException("Cannot edit a receipt.");

    public override void Delete(int id) =>
        throw new InvalidOperationException("Cannot delete a receipt.");
}
```
- דורס את Update ו-Delete עם exception
- מבטיח שקבלה לעולם לא תשתנה (Immutability)
- זה דוגמה ל-Polymorphism: אותו ממשק, התנהגות שונה

### FileEmailService — שליחת/לוג מיילים
```csharp
public class FileEmailService : IEmailService
{
    // קונסטרקטור 1: שליחה אמיתית דרך Gmail SMTP (MailKit)
    public FileEmailService(string fromEmail, string appPassword) { ... }

    // קונסטרקטור 2: שמירה לקובץ לוג (לבדיקות)
    public FileEmailService(string logFolder, bool useFileLog) { ... }
}
```

---

## 6. שכבת BL — הלוגיקה העסקית (Services)

### EventService — ניהול אירועים
| מתודה | מה עושה |
|--------|---------|
| `CreateEvent(ev)` | יוצר אירוע, מייצר ID אוטומטי, מוודא שם ומנהל |
| `GetAll()` | כל האירועים |
| `GetByManager(id)` | אירועים שהמשתמש מנהל |
| `GetByParticipant(id)` | אירועים שהמשתמש משתתף בהם |
| `UpdateEvent(requesterId, ev)` | עדכון — רק המנהל יכול |
| `IsManager(eventId, userId)` | בדיקת הרשאה |

### ParticipantService — ניהול משתתפים
| מתודה | מה עושה |
|--------|---------|
| `AddParticipantToEvent(eventId, p)` | מוסיף משתתף + שולח מייל הרשמה |
| `ConfirmAttendance(id, bool)` | מסמן הגעה/דחייה + מפעיל event |
| `SendPendingInvitations(eventId, link)` | שולח הזמנות למי שלא ענה |
| `GetEventParticipants(eventId)` | רשימת משתתפי אירוע |

### FinanceService — ניהול כספי
| מתודה | מה עושה |
|--------|---------|
| `RegisterPayment(participantId, amount)` | רושם תשלום + מפעיל event |
| `AddVendorDebt(vendorId, amount, receipt?)` | מוסיף חוב לספק + קבלה |
| `AddVendor(eventId, vendor)` | מוסיף ספק חדש לאירוע |
| `SendPaymentReminders(eventId, bankDetails)` | תזכורת למי שלא שילם |
| `GetFinancialSummary(eventId)` | סיכום: נכנס / יוצא / יתרה |
| `GetAllVendorReceiptsSorted(eventId)` | כל הקבלות ממוינות (SelectMany) |

**SelectMany בפעולה:**
```csharp
_vendors.GetAll()
    .Where(v => ev.VendorAllocationIds.Contains(v.Id))  // ספקים של האירוע
    .SelectMany(v => v.Receipts)  // שיטוח: מרשימה של רשימות → רשימה אחת
    .OrderByDescending(r => r.Date)  // מיון לפי תאריך יורד
    .Select(r => (r.ReceiptNumber, r.Amount));  // projection
```

### PollService — ניהול סקרים
| מתודה | מה עושה |
|--------|---------|
| `CreatePoll(eventId, name, date, questions)` | יוצר סקר + מפעיל event |
| `SubmitVote(pollId, questionId, participantId, option)` | הצבעה (מעדכן אם קיימת) |
| `GetPollResults(pollId)` | תוצאות עם חישוב אחוזים |
| `IsPollOpen(pollId)` | האם הסקר פתוח להצבעה |
| `GetEventPolls(eventId)` | סקרי האירוע |

### NotificationService — מנוע התראות (Observer Pattern)
```csharp
public void SubscribeTo(ParticipantService ps, FinanceService fs, PollService polls)
{
    ps.AttendanceChanged += OnAttendanceChanged;   // כשמישהו מאשר הגעה
    fs.PaymentReceived += OnPaymentReceived;       // כשמישהו משלם
    polls.PollCreated += OnPollCreated;            // כשנוצר סקר חדש
    polls.PollAnswerSubmitted += OnPollAnswerSubmitted; // כשמישהו מצביע
}
```
**איך זה עובד:**
1. `ParticipantService` מגדיר: `public event Action<int, bool>? AttendanceChanged;`
2. כשמישהו מאשר הגעה: `AttendanceChanged?.Invoke(participantId, isAttending);`
3. `NotificationService` שומע ושולח מייל למנהלים שביקשו עדכונים

זה Observer Pattern — שירות אחד מודיע, שירות אחר מגיב, בלי שהם מכירים זה את זה ישירות.

### PersonService — כניסה והרשמה
| מתודה | מה עושה |
|--------|---------|
| `Register(name, email, password)` | הרשמת מנהל חדש |
| `TryLoginManager(email, password)` | ניסיון כניסה כמנהל |
| `TryLoginParticipant(email, password)` | ניסיון כניסה כמשתתף |
| `Login(email, password)` | כניסה (זורק exception אם נכשל) |

---

## 7. שכבת API — Controllers + אבטחה

### JWT Authentication (אימות)
```csharp
// בכניסה — נוצר Token:
var token = new JwtSecurityToken(
    issuer: "GatherUp.API",
    audience: "GatherUp.Client",
    claims: [NameIdentifier, Name, Email, Role],
    expires: DateTime.UtcNow.AddHours(8));
```
- המשתמש מתחבר ומקבל Token (מחרוזת מוצפנת)
- בכל בקשה הוא שולח את ה-Token ב-Header
- `[Authorize]` על Controller = חובה להיות מחובר
- `[AllowAnonymous]` = גם בלי Token

### ExceptionMiddleware — טיפול בשגיאות
```csharp
int statusCode = ex switch
{
    NotFoundException      => 404,  // לא נמצא
    ValidationException    => 400,  // קלט לא תקין
    UnauthorizedException  => 401,  // לא מחובר
    ForbiddenException     => 403,  // אין הרשאה
    LockedReceiptException => 400,  // ניסיון לערוך קבלה
    _                      => 500   // שגיאה פנימית
};
```
- תופס כל Exception שנזרק בכל השכבות
- ממיר אותו ל-HTTP Status Code מתאים
- מחזיר JSON עם הודעת שגיאה

### Program.cs — הגדרת ה-DI (Dependency Injection)
```csharp
// Repositories — Singleton (אובייקט אחד לכל חיי האפליקציה)
builder.Services.AddSingleton<IRepository<Event>>(_ => new XmlRepository<Event>(xmlFolder));

// Services — Singleton (כי ה-Repositories הם Singleton)
builder.Services.AddSingleton<EventService>();
builder.Services.AddSingleton<NotificationService>(sp => {
    var ns = new NotificationService(...);
    ns.SubscribeTo(...);  // רישום ל-events
    return ns;
});
```
**מה זה DI:** במקום שכל class ייצור את התלויות שלו בעצמו,
המערכת מזריקה אותן דרך ה-Constructor. זה מאפשר להחליף מימוש בקלות.

---

## 8. מנגנונים מתקדמים — סיכום

| מנגנון | איפה בקוד | הסבר |
|--------|-----------|------|
| Abstract Class | `Person` | מחלקת בסיס שלא ניתן ליצור ממנה אובייקט |
| Inheritance | `EventManager : Person` | ירושה — מקבל את כל השדות של Person |
| Generics | `IRepository<T>` | קוד אחד לכל סוג ישות |
| Generic Constraints | `where T : class, IEntity, new()` | הגבלות על הטיפוס הגנרי |
| Record (Immutable) | `ReceiptDetails` | אובייקט שלא ניתן לשנות |
| Events / Observer | `PaymentReceived`, `AttendanceChanged` | תקשורת בין שירותים |
| LINQ | כל ה-Services | שאילתות על collections |
| SelectMany | `GetAllVendorReceiptsSorted` | שיטוח רשימות מקוננות |
| Polymorphism | `ReceiptXmlRepository.Update` → override | התנהגות שונה ביורש |
| DI | `Program.cs` | הזרקת תלויות |
| JWT | `AuthController` | אבטחת API |
| Middleware | `ExceptionMiddleware` | טיפול חוצה-שכבות בשגיאות |
| lock (Thread Safety) | `XmlRepository` | מניעת גישה מקבילית |
| Async/Await | `IEmailService.SendAsync` | עבודה אסינכרונית |
| XML Serialization | `XMLSerializer`, `XmlRepository` | שמירת נתונים לקובץ |

---

## 9. זרימות לדוגמה

### זרימה א': משתתף מאשר הגעה
```
1. לחיצה על "אשר הגעה" בממשק
2. דפדפן שולח: PUT /api/participants/1/attendance {isAttending: true}
3. ParticipantsController → ParticipantService.ConfirmAttendance(1, true)
4. ParticipantService:
   - שולף משתתף מ-XmlRepository
   - מעדכן IsAttending = true
   - שומר ב-XML
   - מפעיל event: AttendanceChanged(1, true)
5. NotificationService שומע → שולח מייל למנהלים
6. Controller מחזיר 204 (הצלחה)
7. ממשק מציג: "הגעה אושרה ✓"
```

### זרימה ב': רישום תשלום
```
1. מנהל מכניס מזהה משתתף + סכום ולוחץ "רשום תשלום"
2. POST /api/financial/participants/1/payment {amount: 200}
3. FinancialController → FinanceService.RegisterPayment(1, 200)
4. FinanceService:
   - מוודא שהסכום חיובי
   - מעדכן HasPaid=true, AmountContributed+=200
   - מפעיל event: PaymentReceived(1, 200)
5. NotificationService → מייל למנהל: "Sara שילמה 200₪"
```

### זרימה ג': הצבעה בסקר
```
1. משתתף בוחר אפשרות מה-dropdown ולוחץ "שלח הצבעה"
2. POST /api/polls/1/vote {questionId:1, selectedOption:"01/08/2025"}
3. PollsController → PollService.SubmitVote(1, 1, userId, "01/08/2025")
4. PollService:
   - מוודא שהסקר פתוח (ClosingDate לא עבר)
   - מוצא את השאלה
   - קורא ל-question.Answer(participantId, option)
   - אם כבר הצביע → מעדכן, אחרת → מוסיף
   - מפעיל event: PollAnswerSubmitted
5. NotificationService → מייל למנהל
```

---

## 10. מבנה הקבצים

```
GatherUpSystem.core/
├── DO/                     ← Data Objects (מודלים)
│   ├── Person.cs           ← Abstract base class
│   ├── EventManager.cs     ← מנהל אירוע
│   ├── EventHost.cs        ← בעל האירוע
│   ├── Participant.cs      ← משתתף
│   ├── Event.cs            ← אירוע
│   ├── Poll.cs             ← סקר
│   ├── PollQuestion.cs     ← שאלה בסקר
│   ├── VendorAllocation.cs ← ספק
│   ├── ReceiptDetails.cs   ← קבלה (record)
│   └── MailingPreference.cs← Enums
├── Interfaces/
│   ├── IEntity.cs
│   ├── IRepository.cs
│   ├── IEmailService.cs
│   └── IEventNotifications.cs
└── Exceptions/
    └── AppExceptions.cs    ← NotFoundException, ValidationException, etc.

GatherUp.BL/
├── EventService.cs
├── ParticipantService.cs
├── FinanceService.cs
├── PollService.cs
├── PersonService.cs
└── NotificationService.cs

GatherUp.infrastructure/
├── XML/
│   ├── XmlRepository.cs        ← Generic repository
│   ├── ReceiptXmlRepository.cs ← Override for immutable receipts
│   ├── XMLSerializer.cs        ← Serialize/Deserialize
│   └── XMLDocManager.cs        ← XDocument helper
├── Memory/
│   └── MemoryRepository.cs     ← In-memory alternative
└── Services/
    └── FileEmailService.cs     ← SMTP / File-log email

GatherUp.API/
├── Program.cs              ← DI, JWT, Pipeline
├── Controllers/
│   ├── AuthController.cs
│   ├── EventsController.cs
│   ├── ParticipantsController.cs
│   ├── PollsController.cs
│   ├── FinancialController.cs
│   └── PersonController.cs
├── Middleware/
│   └── ExceptionMiddleware.cs
└── wwwroot/
    └── index.html          ← ממשק משתמש (HTML + JS)
```

---

## 11. איך להריץ

```bash
# בדיקת הסימולציה (Console)
dotnet run --project GatherUp.Tests

# הרצת ה-API עם ממשק
dotnet run --project GatherUp.API
# פתחי בדפדפן: http://localhost:5178
```
