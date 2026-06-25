using System.Xml.Linq;

namespace Infrastructure.GatherUp.XML
{
    public static class XMLDocManager
    {
        public static XDocument LoadOrCreate(string filePath, string rootName)
        {
            if (File.Exists(filePath))
                return XDocument.Load(filePath);

            return new XDocument(new XElement(rootName));
        }

        public static void Save(XDocument doc, string filePath)
        {
            doc.Save(filePath);
        }

        public static XElement? FindById(XDocument doc, int id)
        {
            return doc.Root?.Elements()
                .FirstOrDefault(e => (int?)e.Attribute("Id") == id
                                  || (int?)e.Element("Id") == id);
        }

        public static void AddElement(XDocument doc, XElement element)
        {
            doc.Root!.Add(element);
        }

        public static void RemoveById(XDocument doc, int id)
        {
            FindById(doc, id)?.Remove();
        }
    }
}
