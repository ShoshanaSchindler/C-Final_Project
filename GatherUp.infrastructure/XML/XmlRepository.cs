using GatherUp.Core.Interfaces;

namespace Infrastructure.GatherUp.XML
{
    // Wrapper for serialization - holds a list of T
    public class EntityList<T>
    {
        public List<T> Items { get; set; } = new();
    }

    public class XmlRepository<T> : IRepository<T> where T : class, IEntity, new()
    {
        protected readonly string _filePath;
        private readonly object _lock = new();

        public XmlRepository(string folderPath)
        {
            Directory.CreateDirectory(folderPath);
            _filePath = Path.Combine(folderPath, $"{typeof(T).Name}.xml");
        }

        private List<T> ReadAll()
        {
            return XMLSerializer.Load<EntityList<T>>(_filePath).Items;
        }

        private void WriteAll(List<T> items)
        {
            XMLSerializer.Save(_filePath, new EntityList<T> { Items = items });
        }

        public virtual void Add(T entity)
        {
            lock (_lock)
            {
                var list = ReadAll();
                list.Add(entity);
                WriteAll(list);
            }
        }

        public virtual T? GetById(int id)
        {
            lock (_lock)
            {
                return ReadAll().FirstOrDefault(e => e.Id == id);
            }
        }

        public virtual IEnumerable<T> GetAll()
        {
            lock (_lock)
            {
                return ReadAll();
            }
        }

        public virtual void Update(T entity)
        {
            lock (_lock)
            {
                var list = ReadAll();
                int index = list.FindIndex(e => e.Id == entity.Id);
                if (index == -1) throw new KeyNotFoundException($"Entity with Id {entity.Id} was not found.");
                list[index] = entity;
                WriteAll(list);
            }
        }

        public virtual void Delete(int id)
        {
            lock (_lock)
            {
                var list = ReadAll();
                list.RemoveAll(e => e.Id == id);
                WriteAll(list);
            }
        }
    }
}
