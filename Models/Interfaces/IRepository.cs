namespace SkillSwap_Second_delieverable.Models.Interfaces
{
    // Common CRUD contract shared by all supported entities.
    public interface IRepository<T> where T : class
    {
        Task<IEnumerable<T>> GetAllAsync();
        Task<T?> GetByIdAsync(int id);

        // Returns rows whose columns equal every property of the filter object,
        // e.g. FindAsync(new { UserId = id, IsRead = false }).
        Task<IEnumerable<T>> FindAsync(object filter);

        Task<int> AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(int id);
    }
}
