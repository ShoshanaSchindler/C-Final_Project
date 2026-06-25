using GatherUp.BL;
using GatherUp.Core.DO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GatherUp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FinancialController : ControllerBase
    {
        private readonly FinanceService _financeService;
        private readonly EventService _eventService;

        public FinancialController(FinanceService financeService, EventService eventService)
        {
            _financeService = financeService;
            _eventService   = eventService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET api/financial/event/{eventId}/summary
        [HttpGet("event/{eventId}/summary")]
        public IActionResult GetSummary(int eventId)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            var summary = _financeService.GetFinancialSummary(eventId);
            return Ok(new
            {
                payments    = summary.Payments.Select(p => new { p.Participant.Name, p.Amount }),
                vendorDebts = summary.VendorDebts.Select(v => new { v.Vendor.Name, v.Amount }),
                balance     = summary.Balance
            });
        }

        // GET api/financial/event/{eventId}/vendors
        [HttpGet("event/{eventId}/vendors")]
        public IActionResult GetVendors(int eventId) =>
            Ok(_financeService.GetEventVendors(eventId));

        // GET api/financial/event/{eventId}/receipts
        [HttpGet("event/{eventId}/receipts")]
        public IActionResult GetReceipts(int eventId)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            var receipts = _financeService.GetAllVendorReceiptsSorted(eventId);
            return Ok(receipts.Select(r => new { r.ReceiptNumber, r.Amount }));
        }

        // POST api/financial/event/{eventId}/vendors — הוספת ספק
        [HttpPost("event/{eventId}/vendors")]
        public IActionResult AddVendor(int eventId, [FromBody] VendorAllocation vendor)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            _financeService.AddVendor(eventId, vendor);
            return Ok(vendor);
        }

        // POST api/financial/vendors/{vendorId}/debt — הוספת חוב
        [HttpPost("vendors/{vendorId}/debt")]
        public IActionResult AddDebt(int vendorId, [FromBody] DebtRequest req)
        {
            _financeService.AddVendorDebt(vendorId, req.Amount);
            return NoContent();
        }

        // POST api/financial/participants/{participantId}/payment — רישום תשלום
        [HttpPost("participants/{participantId}/payment")]
        public IActionResult RegisterPayment(int participantId, [FromBody] PaymentRequest req)
        {
            _financeService.RegisterPayment(participantId, req.Amount);
            return NoContent();
        }

        // POST api/financial/event/{eventId}/reminders — שליחת תזכורות
        [HttpPost("event/{eventId}/reminders")]
        public IActionResult SendReminders(int eventId, [FromBody] ReminderRequest req)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            _financeService.SendPaymentReminders(eventId, req.BankDetails);
            return Ok(new { message = "Reminders sent." });
        }
    }

    public record DebtRequest(decimal Amount);
    public record PaymentRequest(decimal Amount);
    public record ReminderRequest(string BankDetails);
}
