using GatherUp.Core.Interfaces;

namespace GatherUp.Core.DO
{
    /// <summary>
    /// רשומה קפואה (Immutable Record) — מייצגת קבלה פיננסית שלא ניתנת לשינוי לאחר יצירתה.
    /// </summary>
    public record ReceiptDetails : IEntity
    {
        public int Id { get; set; }
        public string ReceiptNumber { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public DateTime Date { get; init; }
        public string FilePath { get; init; } = string.Empty;

        public ReceiptDetails() { }

        public ReceiptDetails(int id, string receiptNumber, decimal amount, DateTime date, string filePath)
        {
            Id = id;
            ReceiptNumber = receiptNumber;
            Amount = amount;
            Date = date;
            FilePath = filePath;
        }
    }
}
