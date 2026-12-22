using System.Text.RegularExpressions;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.ViewModels;

namespace SkillSwap_Second_delieverable.Services
{
    public interface IMatchingService
    {
        Task<MatchesViewModel> FindMatchesAsync(string userId);
    }

    /*
        Rule-based matching (no AI). A student is suggested only when they teach
        something you want to learn. The score is out of 100:

          Skill      50  the titles share a keyword
                     30  otherwise, the category is the same (not for "Other")
          Level      20  their level is at least the level you asked for
          Mutual     20  they also want to learn something you teach
          Time        5  per shared time slot, up to 10
    */
    public class MatchingService : IMatchingService
    {
        public const int TitlePoints = 50;
        public const int CategoryPoints = 30;
        public const int LevelPoints = 20;
        public const int MutualPoints = 20;
        public const int PointsPerSlot = 5;
        public const int MaxTimePoints = 10;

        // Words too general to show that two titles are about the same skill.
        private static readonly HashSet<string> IgnoredWords = new()
        {
            "a", "an", "and", "the", "of", "in", "on", "for", "to", "with", "i", "my", "how",
            "basic", "basics", "intro", "introduction", "beginner", "intermediate", "advanced",
            "learn", "learning", "teaching", "help", "course", "class", "lessons", "skill", "skills",
            "design", "development", "programming", "language", "spoken", "online"
        };

        private readonly ISkillRepository _skills;
        private readonly IStudentDirectory _students;
        private readonly IAvailabilityService _availability;

        public MatchingService(
            ISkillRepository skills, IStudentDirectory students, IAvailabilityService availability)
        {
            _skills = skills;
            _students = students;
            _availability = availability;
        }

        public async Task<MatchesViewModel> FindMatchesAsync(string userId)
        {
            var allSkills = await _skills.GetAllSkills();
            var students = await _students.GetAllAsync();
            var availability = await _availability.GetAllAsync();

            var wanted = allSkills.Where(s => s.StudentId == userId && s.ListingType == SkillOptions.Learn).ToList();
            var offered = allSkills.Where(s => s.StudentId == userId && s.ListingType == SkillOptions.Teach).ToList();
            var mySlots = availability.GetValueOrDefault(userId) ?? new List<string>();

            var matches = new List<PartnerMatch>();

            foreach (var partner in allSkills.Where(s => s.StudentId != userId).GroupBy(s => s.StudentId))
            {
                if (!students.TryGetValue(partner.Key, out var student)) continue;

                // Every (skill I want, skill they teach) pair that matches, best first.
                var pairs = (
                        from want in wanted
                        from teach in partner.Where(s => s.ListingType == SkillOptions.Teach)
                        let points = SubjectPoints(want, teach)
                        where points > 0
                        let levelOk = LevelRank(teach.Level) >= LevelRank(want.Level)
                        orderby points + (levelOk ? LevelPoints : 0) descending, teach.SkillId descending
                        select new SkillPair(want, teach, points, levelOk))
                    .ToList();

                if (pairs.Count == 0) continue;

                var best = pairs[0];

                var mutual = (
                        from theirWant in partner.Where(s => s.ListingType == SkillOptions.Learn)
                        from mine in offered
                        let points = SubjectPoints(theirWant, mine)
                        where points > 0
                        orderby points descending
                        select new SkillPair(theirWant, mine, points,
                            LevelRank(mine.Level) >= LevelRank(theirWant.Level)))
                    .FirstOrDefault();

                var shared = mySlots.Intersect(availability.GetValueOrDefault(partner.Key) ?? new List<string>()).ToList();

                var score = best.SubjectPoints
                    + (best.LevelOk ? LevelPoints : 0)
                    + (mutual != null ? MutualPoints : 0)
                    + Math.Min(shared.Count * PointsPerSlot, MaxTimePoints);

                matches.Add(new PartnerMatch
                {
                    Student = student,
                    Score = score,
                    Best = best,
                    OtherSkills = pairs.Select(p => p.Offered).Where(s => s.SkillId != best.Offered.SkillId)
                        .DistinctBy(s => s.SkillId).ToList(),
                    Mutual = mutual,
                    SharedSlots = shared
                });
            }

            return new MatchesViewModel
            {
                WantedCount = wanted.Count,
                OfferedCount = offered.Count,
                HasAvailability = mySlots.Count > 0,
                // Compatible time slots come first among equal scores, as the proposal asks.
                Matches = matches
                    .OrderByDescending(m => m.Score)
                    .ThenByDescending(m => m.SharedSlots.Count)
                    .ThenBy(m => m.Student.FullName)
                    .ToList()
            };
        }

        public static int SubjectPoints(Skill wanted, Skill offered)
        {
            // Identical titles always count as the same skill, even when every word is a general one
            // (e.g. "Programming" and "Programming"), so both students see the same score.
            if (SameTitle(wanted.Title, offered.Title)) return TitlePoints;

            if (Keywords(wanted.Title).Overlaps(Keywords(offered.Title))) return TitlePoints;

            return wanted.Category == offered.Category && wanted.Category != "Other" ? CategoryPoints : 0;
        }

        private static bool SameTitle(string a, string b) =>
            string.Equals(string.Join(' ', Regex.Matches(a.ToLowerInvariant(), @"[\p{L}\p{N}+#]+").Select(m => m.Value)),
                          string.Join(' ', Regex.Matches(b.ToLowerInvariant(), @"[\p{L}\p{N}+#]+").Select(m => m.Value)));

        // Keeps + and # so that C, C++ and C# stay different skills.
        private static HashSet<string> Keywords(string title) =>
            Regex.Matches(title.ToLowerInvariant(), @"[\p{L}\p{N}+#]+")
                .Select(m => m.Value)
                .Where(word => !IgnoredWords.Contains(word))
                .ToHashSet();

        private static int LevelRank(string level) => Array.IndexOf(SkillOptions.Levels, level);
    }
}
