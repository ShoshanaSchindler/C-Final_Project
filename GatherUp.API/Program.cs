using GatherUp.BL;
using GatherUp.Core.DO;
using GatherUp.Core.Interfaces;
using Infrastructure.GatherUp.Services;
using Infrastructure.GatherUp.XML;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using GatherUp.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ── Paths ──
var xmlFolder      = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["DataPaths:XmlFolder"]!);
var receiptsFolder = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["DataPaths:ReceiptsFolder"]!);
var emailLogFolder = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["DataPaths:EmailLogFolder"]!);

Directory.CreateDirectory(xmlFolder);
Directory.CreateDirectory(receiptsFolder);
Directory.CreateDirectory(emailLogFolder);

// ── Repositories ──
builder.Services.AddSingleton<IRepository<Event>>(_         => new XmlRepository<Event>(xmlFolder));
builder.Services.AddSingleton<IRepository<EventManager>>(_  => new XmlRepository<EventManager>(xmlFolder));
builder.Services.AddSingleton<IRepository<EventHost>>(_     => new XmlRepository<EventHost>(xmlFolder));
builder.Services.AddSingleton<IRepository<Participant>>(_   => new XmlRepository<Participant>(xmlFolder));
builder.Services.AddSingleton<IRepository<VendorAllocation>>(_ => new XmlRepository<VendorAllocation>(xmlFolder));
builder.Services.AddSingleton<IRepository<Poll>>(_          => new XmlRepository<Poll>(xmlFolder));
builder.Services.AddSingleton<IRepository<ReceiptDetails>>(_ => new ReceiptXmlRepository(xmlFolder, receiptsFolder));

// ── Email ──
builder.Services.AddSingleton<IEmailService>(_ => new FileEmailService(
    builder.Configuration["Email:From"]!,
    builder.Configuration["Email:AppPassword"]!));

// ── BL Services ──
builder.Services.AddSingleton<PersonService>();
builder.Services.AddSingleton<EventService>();
builder.Services.AddSingleton<ParticipantService>();
builder.Services.AddSingleton<FinanceService>();
builder.Services.AddSingleton<PollService>();
builder.Services.AddSingleton<NotificationService>(sp =>
{
    var ns = new NotificationService(
        sp.GetRequiredService<IRepository<Participant>>(),
        sp.GetRequiredService<IRepository<EventManager>>(),
        sp.GetRequiredService<IRepository<Event>>(),
        sp.GetRequiredService<IEmailService>());
    // רישום ל-events של שאר השירותים
    ns.SubscribeTo(
        sp.GetRequiredService<ParticipantService>(),
        sp.GetRequiredService<FinanceService>(),
        sp.GetRequiredService<PollService>());
    return ns;
});

// ── JWT ──
var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// ── Swagger ──
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "GatherUp API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description  = "הכנס: Bearer {token}"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ── Seed initial data if XML files don't exist yet ──
using (var scope = app.Services.CreateScope())
{
    // Force NotificationService creation so it subscribes to events
    _ = scope.ServiceProvider.GetRequiredService<NotificationService>();

    var evRepo   = scope.ServiceProvider.GetRequiredService<IRepository<Event>>();
    var mgRepo   = scope.ServiceProvider.GetRequiredService<IRepository<EventManager>>();
    var hostRepo = scope.ServiceProvider.GetRequiredService<IRepository<EventHost>>();
    var partRepo = scope.ServiceProvider.GetRequiredService<IRepository<Participant>>();
    var vendRepo = scope.ServiceProvider.GetRequiredService<IRepository<VendorAllocation>>();
    var pollRepo = scope.ServiceProvider.GetRequiredService<IRepository<Poll>>();

    if (!mgRepo.GetAll().Any())
    {
        mgRepo.Add(new EventManager { Id = 1, Name = "Miriam Manager", Email = "miriam@gatherup.com", Password = "pass1234" });
        mgRepo.Add(new EventManager { Id = 2, Name = "Shoshana Admin", Email = "shoshana@gatherup.com", Password = "pass5678" });
        hostRepo.Add(new EventHost { Id = 1, Name = "Rachel Host", Email = "rachel@gatherup.com" });
        partRepo.Add(new Participant { Id = 1, Name = "Sara Cohen", Email = "sara@example.com", Password = "sara1234", HasPaid = false });
        partRepo.Add(new Participant { Id = 2, Name = "Leah Levi", Email = "leah@example.com", Password = "leah1234", IsAttending = true, HasPaid = true, AmountContributed = 150 });
        partRepo.Add(new Participant { Id = 3, Name = "Miriam Manager", Email = "miriam@gatherup.com", Password = "pass1234", IsAttending = true, HasPaid = false });
        vendRepo.Add(new VendorAllocation { Id = 1, Name = "Jerusalem Hall Rental", AmountOwed = 3500 });
        vendRepo.Add(new VendorAllocation { Id = 2, Name = "Tel Aviv Catering", AmountOwed = 1800 });
        pollRepo.Add(new Poll { Id = 1, Name = "Opening Gala Preferences", ClosingDate = new DateTime(2026, 8, 1), Questions = new() { new PollQuestion { Id = 1, QuestionText = "מה התאריך המועדף?", Options = new() { "01/08/2025", "08/08/2025", "15/08/2025" } }, new PollQuestion { Id = 2, QuestionText = "מה השעה המועדפת?", Options = new() { "17:00", "18:00", "19:00" } } } });
        pollRepo.Add(new Poll { Id = 2, Name = "Summer Reunion Poll", ClosingDate = new DateTime(2026, 9, 1), Questions = new() { new PollQuestion { Id = 1, QuestionText = "מה התאריך המועדף?", Options = new() { "05/09/2025", "12/09/2025", "20/09/2025" } }, new PollQuestion { Id = 2, QuestionText = "מה השעה המועדפת?", Options = new() { "17:00", "18:00", "19:00" } } } });
        evRepo.Add(new Event { Id = 1, Name = "GatherUp Opening Gala", Date = new DateTime(2025, 8, 15, 18, 0, 0), Location = "Jerusalem Grand Hall", EventManagerId = 1, EventHostId = 1, ParticipantIds = new() { 1, 2 }, VendorAllocationIds = new() { 1 }, PollIds = new() { 1 } });
        evRepo.Add(new Event { Id = 2, Name = "Summer Reunion", Date = new DateTime(2025, 9, 20, 17, 0, 0), Location = "Tel Aviv Beach", EventManagerId = 2, EventHostId = 1, ParticipantIds = new() { 3 }, VendorAllocationIds = new() { 2 }, PollIds = new() { 2 } });
    }
}

// ── Pipeline (order matters!) ──
// 1. Global error handler — must be first
app.UseMiddleware<ExceptionMiddleware>();

// 2. Static files — short-circuit before routing
app.UseDefaultFiles(); // serves index.html for "/"
app.UseStaticFiles();

// 3. Swagger (dev only)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 4. Auth — authentication before authorization
app.UseAuthentication();
app.UseAuthorization();

// 5. Controllers
app.MapControllers();

app.Run();
