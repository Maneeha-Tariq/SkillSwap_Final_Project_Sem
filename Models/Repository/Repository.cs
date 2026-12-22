using System.Reflection;
using Dapper;
using Microsoft.Data.SqlClient;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;

namespace SkillSwap_Second_delieverable.Models.Repository
{
    // Dapper-based generic repository. Table/primary-key names are explicitly
    // mapped so user input can never become a SQL identifier.
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly string _connectionString;
        private readonly string _tableName;
        private readonly string _keyColumn;
        private readonly string _keyProperty;

        public Repository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection is missing.");

            (_tableName, _keyColumn, _keyProperty) = GetEntityMapping();
        }

        private static (string Table, string KeyColumn, string KeyProperty) GetEntityMapping()
        {
            if (typeof(T) == typeof(Skill))
                return ("Skills", "SkillId", "SkillId");

            if (typeof(T) == typeof(Notification))
                return ("Notifications", "NotificationId", "NotificationId");

            if (typeof(T) == typeof(ExchangeRequest))
                return ("ExchangeRequests", "RequestId", "RequestId");

            if (typeof(T) == typeof(LearningPlanItem))
                return ("LearningPlanItems", "LearningPlanItemId", "LearningPlanItemId");

            if (typeof(T) == typeof(AvailabilitySlot))
                return ("AvailabilitySlots", "AvailabilitySlotId", "AvailabilitySlotId");

            if (typeof(T) == typeof(LearningSession))
                return ("LearningSessions", "SessionId", "SessionId");

            if (typeof(T) == typeof(SessionRating))
                return ("Ratings", "RatingId", "RatingId");

            throw new NotSupportedException(
                $"No database mapping has been configured for {typeof(T).Name}.");
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryAsync<T>($"SELECT * FROM [{_tableName}]");
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = $"SELECT * FROM [{_tableName}] WHERE [{_keyColumn}] = @Id";
            return await connection.QueryFirstOrDefaultAsync<T>(sql, new { Id = id });
        }

        public async Task<IEnumerable<T>> FindAsync(object filter)
        {
            var conditions = new List<string>();
            var parameters = new DynamicParameters();

            foreach (var property in filter.GetType().GetProperties())
            {
                // Column names must match a real entity property, so they are never free text.
                var column = typeof(T).GetProperty(property.Name)
                    ?? throw new ArgumentException($"{typeof(T).Name} has no property {property.Name}.");

                conditions.Add($"[{column.Name}] = @{column.Name}");
                parameters.Add(column.Name, property.GetValue(filter));
            }

            if (conditions.Count == 0)
                throw new ArgumentException("At least one filter property is required.", nameof(filter));

            using var connection = new SqlConnection(_connectionString);
            var sql = $"SELECT * FROM [{_tableName}] WHERE {string.Join(" AND ", conditions)}";
            return await connection.QueryAsync<T>(sql, parameters);
        }

        public virtual async Task<int> AddAsync(T entity)
        {
            using var connection = new SqlConnection(_connectionString);

            var properties = GetWritableProperties().ToArray();
            var columns = string.Join(", ", properties.Select(p => $"[{p.Name}]"));
            var parameters = string.Join(", ", properties.Select(p => "@" + p.Name));
            var sql = $"INSERT INTO [{_tableName}] ({columns}) VALUES ({parameters}); SELECT CAST(SCOPE_IDENTITY() AS int);";

            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public virtual async Task UpdateAsync(T entity)
        {
            using var connection = new SqlConnection(_connectionString);

            var properties = GetWritableProperties().ToArray();
            var assignments = string.Join(", ", properties.Select(p => $"[{p.Name}] = @{p.Name}"));
            var sql = $"UPDATE [{_tableName}] SET {assignments} WHERE [{_keyColumn}] = @{_keyProperty}";

            await connection.ExecuteAsync(sql, entity);
        }

        public virtual async Task DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = $"DELETE FROM [{_tableName}] WHERE [{_keyColumn}] = @Id";
            await connection.ExecuteAsync(sql, new { Id = id });
        }

        private IEnumerable<PropertyInfo> GetWritableProperties()
        {
            return typeof(T).GetProperties()
                .Where(p => p.CanRead && p.CanWrite &&
                    !string.Equals(p.Name, _keyProperty, StringComparison.OrdinalIgnoreCase));
        }
    }
}
