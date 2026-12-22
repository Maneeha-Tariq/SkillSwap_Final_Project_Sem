using Microsoft.AspNetCore.Identity;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Models;

namespace SkillSwap_Second_delieverable.Services
{
    public interface IAdminService
    {
        Task<bool> DeleteUserAsync(string currentAdminId, string targetId);
    }

    public class AdminService : IAdminService
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly IUserDataCleaner _cleaner;
        private readonly IStudentDirectory _students;

        public AdminService(UserManager<ApplicationUser> users, IUserDataCleaner cleaner, IStudentDirectory students)
        {
            _users = users; _cleaner = cleaner; _students = students;
        }

        // Admins can never be deleted from the screen, and nobody can delete their own account here.
        public static bool CanDelete(string currentAdminId, string targetId, bool targetIsAdmin) =>
            currentAdminId != targetId && !targetIsAdmin;

        public async Task<bool> DeleteUserAsync(string currentAdminId, string targetId)
        {
            var user = await _users.FindByIdAsync(targetId);
            if (user == null || !CanDelete(currentAdminId, targetId, await _users.IsInRoleAsync(user, AppRoles.Admin)))
                return false;

            await _cleaner.RemoveUserDataAsync(targetId);
            var result = await _users.DeleteAsync(user);
            _students.Invalidate();
            return result.Succeeded;
        }
    }
}
