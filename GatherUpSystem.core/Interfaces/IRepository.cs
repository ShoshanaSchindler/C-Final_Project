
using System.Collections.Generic;
using GatherUp.Core.Interfaces;

namespace GatherUp.Core.Interfaces
{
    public interface IRepository<T> where T : class, IEntity
    {
        T? GetById(int id);
        IEnumerable<T> GetAll();
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}