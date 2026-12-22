using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SkillSwap_Second_delieverable.Data;

namespace SkillSwap_Second_delieverable.Services
{
    // Public profile information only: no email, password hash or security data is cached.
    public record StudentSummary(
        string Id, string FullName, string? University, string? Department, int? Semester, string? Bio);

    public interface IStudentDirectory
    {
        Task<IReadOnlyDictionary<string, StudentSummary>> GetAllAsync();
        Task<StudentSummary?> FindAsync(string id);
        void Invalidate();
    }

    public class StudentDirectory : IStudentDirectory
    {
        private const string CacheKey = "students:all";
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMemoryCache _cache;

        public StudentDirectory(UserManager<ApplicationUser> userManager, IMemoryCache cache)
        {
            _userManager = userManager;
            _cache = cache;
        }

        public async Task<IReadOnlyDictionary<string, StudentSummary>> GetAllAsync()
        {
            var students = await _cache.GetOrCreateAsync(CacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                var users = await _userManager.Users.AsNoTracking().ToListAsync();

                return (IReadOnlyDictionary<string, StudentSummary>)users.ToDictionary(
                    u => u.Id,
                    u => new StudentSummary(
                        u.Id,
                        string.IsNullOrWhiteSpace(u.FullName) ? u.UserName ?? "Student" : u.FullName,
                        u.University, u.Department, u.Semester, u.Bio));
            });

            return students!;
        }

        public async Task<StudentSummary?> FindAsync(string id) =>
            (await GetAllAsync()).GetValueOrDefault(id);

        public void Invalidate() => _cache.Remove(CacheKey);
    }
}
