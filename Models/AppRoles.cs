namespace SkillSwap_Second_delieverable.Models
{
    // Role names are kept in one place so controllers, views and tests never mistype them.
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Student = "Student";
    }

    public static class AppPolicies
    {
        // Role-based: any administrator.
        public const string AdminOnly = "AdminOnly";

        // Claim-based: only an administrator that carries the AdminLevel=Super claim
        // (the seeded account) may promote or demote other administrators.
        public const string SuperAdmin = "SuperAdmin";
    }

    public static class AppClaims
    {
        public const string AdminLevel = "AdminLevel";
        public const string SuperLevel = "Super";
    }
}
