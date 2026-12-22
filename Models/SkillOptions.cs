namespace SkillSwap_Second_delieverable.Models
{
    // One shared list so every form and filter offers the same choices.
    public static class SkillOptions
    {
        public const string Teach = "Teach";
        public const string Learn = "Learn";

        public static readonly string[] Categories =
        {
            "Programming", "Web Development", "Graphic Design", "Digital Marketing", "Languages",
            "Office Tools", "Communication", "Photography", "Music & Audio", "Other"
        };

        public static readonly string[] Levels = { "Beginner", "Intermediate", "Advanced" };

        public static readonly string[] ListingTypes = { Teach, Learn };

        public static readonly string[] TimeSlots =
        {
            "Weekday mornings", "Weekday afternoons", "Weekday evenings",
            "Weekend mornings", "Weekend afternoons", "Weekend evenings"
        };

        public static string Icon(string category) => category switch
        {
            "Programming" => "💻",
            "Web Development" => "🌐",
            "Graphic Design" => "🎨",
            "Digital Marketing" => "📢",
            "Languages" => "🗣️",
            "Office Tools" => "📊",
            "Communication" => "🎤",
            "Photography" => "📷",
            "Music & Audio" => "🎵",
            _ => "💡"
        };
    }
}
