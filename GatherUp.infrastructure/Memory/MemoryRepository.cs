using GatherUp.Core.Interfaces;

namespace Infrastructure.GatherUp.Memory
{
    public class MemoryRepository<T> : IRepository<T> where T : class, IEntity
    {
        private readonly List<T> _items = new();

        public void Add(T entity)
        {
            _items.Add(entity);
        }

        public T? GetById(int id)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }

        public IEnumerable<T> GetAll()
        {
            return _items;
        }

        public void Update(T entity)
        {
            int index = _items.FindIndex(item => item.Id == entity.Id);

            if (index == -1)
            {
                throw new KeyNotFoundException($"Entity with Id {entity.Id} was not found.");
            }

            _items[index] = entity;
        }

        public void Delete(int id)
        {
            T? entity = GetById(id);

            if (entity == null)
            {
                return;
            }

            _items.Remove(entity);
        }
    }
}