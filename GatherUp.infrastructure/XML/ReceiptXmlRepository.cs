using System.Xml.Linq;
using GatherUp.Core.DO;
using GatherUp.Core.Interfaces;

namespace Infrastructure.GatherUp.XML
{
    public class ReceiptXmlRepository : XmlRepository<ReceiptDetails>
    {
        private readonly string _receiptStorageFolder;

        public ReceiptXmlRepository(string folderPath, string receiptStorageFolder)
            : base(folderPath)
        {
            _receiptStorageFolder = receiptStorageFolder;
            Directory.CreateDirectory(receiptStorageFolder);
        }

        public override void Add(ReceiptDetails receipt)
        {
            // 1. Copy file to dedicated folder and update path
            if (File.Exists(receipt.FilePath))
            {
                string destFileName = $"{receipt.Id}_{Path.GetFileName(receipt.FilePath)}";
                string destPath = Path.Combine(_receiptStorageFolder, destFileName);
                File.Copy(receipt.FilePath, destPath, overwrite: true);
                receipt = receipt with { FilePath = destPath };
            }

            // 2. Build XElement manually and append to XML
            var doc = XMLDocManager.LoadOrCreate(_filePath, "ArrayOfReceiptDetails");

            var element = new XElement("ReceiptDetails",
                new XAttribute("Id", receipt.Id),
                new XElement("ReceiptNumber", receipt.ReceiptNumber),
                new XElement("Amount", receipt.Amount),
                new XElement("Date", receipt.Date.ToString("o")),
                new XElement("FilePath", receipt.FilePath)
            );

            XMLDocManager.AddElement(doc, element);
            XMLDocManager.Save(doc, _filePath);
        }

        public override ReceiptDetails? GetById(int id)
        {
            var doc = XMLDocManager.LoadOrCreate(_filePath, "ArrayOfReceiptDetails");
            var element = XMLDocManager.FindById(doc, id);
            if (element == null) return null;

            return new ReceiptDetails(
                id: (int)element.Attribute("Id")!,
                receiptNumber: (string)element.Element("ReceiptNumber")!,
                amount: (decimal)element.Element("Amount")!,
                date: DateTime.Parse((string)element.Element("Date")!),
                filePath: (string)element.Element("FilePath")!
            );
        }

        public override void Update(ReceiptDetails entity) =>
            throw new InvalidOperationException("Cannot edit a receipt after creation.");

        public override void Delete(int id) =>
            throw new InvalidOperationException("Cannot delete a receipt after creation.");
    }
}
