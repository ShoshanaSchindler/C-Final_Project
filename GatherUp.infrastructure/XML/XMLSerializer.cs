using System.Xml.Serialization;

namespace Infrastructure.GatherUp.XML
{
    public static class XMLSerializer
    {
        public static void Save<T>(string filePath, T obj) where T : class, new()
        {
            var serializer = new XmlSerializer(typeof(T));
            using var writer = new StreamWriter(filePath);
            serializer.Serialize(writer, obj);
        }

        public static T Load<T>(string filePath) where T : class, new()
        {
            if (!File.Exists(filePath))
                return new T();

            var serializer = new XmlSerializer(typeof(T));
            using var reader = new StreamReader(filePath);
            return (T)serializer.Deserialize(reader)!;
        }
    }
}
