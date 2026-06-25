using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    public record FinancialSummary(
        IEnumerable<(Participant Participant, decimal Amount)> Payments,
        IEnumerable<(VendorAllocation Vendor, decimal Amount)> VendorDebts,
        decimal Balance);

    public class FinanceService
    {
        private readonly IRepository<Participant> _participants;
        private readonly IRepository<VendorAllocation> _vendors;
        private readonly IRepository<Event> _events;
        private readonly IRepository<ReceiptDetails> _receipts;
        private readonly IRepository<EventHost> _hosts;
        private readonly IEmailService _emailService;

        public event Action<int, decimal>? PaymentReceived;

        public FinanceService(
            IRepository<Participant> participants,
            IRepository<VendorAllocation> vendors,
            IRepository<Event> events,
            IRepository<ReceiptDetails> receipts,
            IRepository<EventHost> hosts,
            IEmailService emailService)
        {
            _participants = participants;
            _vendors = vendors;
            _events = events;
            _receipts = receipts;
            _hosts = hosts;
            _emailService = emailService;
        }

        public void RegisterPayment(int participantId, decimal amount)
        {
            if (amount <= 0) throw new ValidationException("Amount must be positive.");
            var p = _participants.GetById(participantId) ?? throw new NotFoundException("Participant", participantId);
            p.HasPaid = true;
            p.AmountContributed += amount;
            _participants.Update(p);
            PaymentReceived?.Invoke(participantId, amount);
        }

        public void AddVendorDebt(int vendorId, decimal amount, ReceiptDetails? receipt = null)
        {
            if (amount <= 0) throw new ValidationException("Amount must be positive.");
            var v = _vendors.GetById(vendorId) ?? throw new NotFoundException("Vendor", vendorId);
            v.AmountOwed += amount;
            if (receipt != null) { v.Receipts.Add(receipt); v.HasReceipt = true; }
            _vendors.Update(v);
        }

        public void AddVendor(int eventId, VendorAllocation vendor)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            if (vendor.Id == 0)
            {
                var all = _vendors.GetAll();
                vendor.Id = all.Any() ? all.Max(v => v.Id) + 1 : 1;
            }
            _vendors.Add(vendor);
            ev.VendorAllocationIds.Add(vendor.Id);
            _events.Update(ev);
        }

        public void SendPaymentReminders(int eventId, string bankDetails)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            var host = _hosts.GetAll().FirstOrDefault(h => h.Id == ev.EventHostId);
            string hostName = host?.Name ?? "מארגן האירוע";
            _participants.GetAll()
                .Where(p => ev.ParticipantIds.Contains(p.Id) && !p.HasPaid)
                .ToList()
                .ForEach(p => _emailService.Send(p.Email, "תזכורת תשלום",
                    $"שלום {p.Name}, נא להעביר תשלום לאירוע '{ev.Name}'. פרטים: {bankDetails}. בברכה, {hostName}"));
        }

        public FinancialSummary GetFinancialSummary(int eventId)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            var payments = _participants.GetAll()
                .Where(p => ev.ParticipantIds.Contains(p.Id) && p.HasPaid)
                .Select(p => (p, p.AmountContributed));
            var vendorDebts = _vendors.GetAll()
                .Where(v => ev.VendorAllocationIds.Contains(v.Id))
                .Select(v => (v, v.AmountOwed));
            decimal balance = _participants.GetAll()
                .Where(p => ev.ParticipantIds.Contains(p.Id) && p.HasPaid && p.IsAttending == true)
                .Sum(p => p.AmountContributed)
                - _vendors.GetAll()
                .Where(v => ev.VendorAllocationIds.Contains(v.Id))
                .Sum(v => v.AmountOwed);
            return new FinancialSummary(payments, vendorDebts, balance);
        }

        public IEnumerable<(string ReceiptNumber, decimal Amount)> GetAllVendorReceiptsSorted(int eventId)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            return _vendors.GetAll()
                .Where(v => ev.VendorAllocationIds.Contains(v.Id))
                .SelectMany(v => v.Receipts)
                .OrderByDescending(r => r.Date)
                .Select(r => (r.ReceiptNumber, r.Amount));
        }

        public IEnumerable<VendorAllocation> GetEventVendors(int eventId)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            return _vendors.GetAll().Where(v => ev.VendorAllocationIds.Contains(v.Id));
        }
    }
}
