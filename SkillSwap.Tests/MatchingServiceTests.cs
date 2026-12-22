using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Services;
using static SkillSwap.Tests.TestData;

namespace SkillSwap.Tests
{
    public class MatchingServiceTests
    {
        private readonly FakeSkillRepository _skills = new();
        private readonly FakeAvailabilityService _availability = new();

        private MatchingService Create(params string[] students) =>
            new(_skills, new FakeStudentDirectory(students), _availability);

        [Fact]
        public void SubjectPoints_SharedKeyword_GivesTitlePoints()
        {
            var wanted = NewSkill(1, "me", "Learn Python", "Programming", type: SkillOptions.Learn);
            var offered = NewSkill(2, "x", "Python Basics", "Web Development");

            Assert.Equal(MatchingService.TitlePoints, MatchingService.SubjectPoints(wanted, offered));
        }

        [Theory]
        [InlineData("Programming", "Programming")]
        [InlineData("programming ", "Programming")]
        public void SubjectPoints_IdenticalTitleIsATitleMatch_EvenWhenAllWordsAreGeneral(string a, string b)
        {
            var wanted = NewSkill(1, "me", a, "Programming", type: SkillOptions.Learn);
            var offered = NewSkill(2, "x", b, "Programming");

            Assert.Equal(MatchingService.TitlePoints, MatchingService.SubjectPoints(wanted, offered));
            Assert.Equal(MatchingService.TitlePoints, MatchingService.SubjectPoints(offered, wanted));
        }

        [Fact]
        public void SubjectPoints_SameCategoryOnly_GivesCategoryPoints()
        {
            var wanted = NewSkill(1, "me", "Java", "Programming", type: SkillOptions.Learn);
            var offered = NewSkill(2, "x", "Rust", "Programming");

            Assert.Equal(MatchingService.CategoryPoints, MatchingService.SubjectPoints(wanted, offered));
        }

        [Fact]
        public void SubjectPoints_OtherCategoryIsNotAMatch()
        {
            var wanted = NewSkill(1, "me", "Knitting", "Other", type: SkillOptions.Learn);
            var offered = NewSkill(2, "x", "Chess", "Other");

            Assert.Equal(0, MatchingService.SubjectPoints(wanted, offered));
        }

        [Theory]
        [InlineData("C++ Basics", "C# Basics")]   // + and # keep C, C++ and C# different
        [InlineData("Beginner Design", "Advanced Design")] // only generic words are shared
        public void SubjectPoints_GenericOrSimilarLookingWordsDoNotMatchTitles(string a, string b)
        {
            var wanted = NewSkill(1, "me", a, "Languages", type: SkillOptions.Learn);
            var offered = NewSkill(2, "x", b, "Office Tools");

            Assert.Equal(0, MatchingService.SubjectPoints(wanted, offered));
        }

        [Fact]
        public async Task FindMatches_RanksBetterMatchFirst_AndScoresOutOfOneHundred()
        {
            _skills.Skills.AddRange(new[]
            {
                NewSkill(1, "me", "Figma", "Graphic Design", "Intermediate", SkillOptions.Learn),
                NewSkill(2, "me", "Spanish", "Languages", "Beginner", SkillOptions.Teach),
                NewSkill(3, "best", "Figma Design", "Graphic Design", "Advanced"),                 // title + level
                NewSkill(4, "best", "Spanish", "Languages", "Beginner", SkillOptions.Learn),         // mutual
                NewSkill(5, "ok", "Photoshop", "Graphic Design", "Beginner"),                       // category, level too low
            });
            _availability.Slots["me"] = new() { "Weekend mornings", "Weekend evenings" };
            _availability.Slots["best"] = new() { "Weekend mornings", "Weekend evenings" };

            var result = await Create("me", "best", "ok").FindMatchesAsync("me");

            Assert.Equal(2, result.Matches.Count);
            Assert.Equal("best", result.Matches[0].Student.Id);
            Assert.Equal(100, result.Matches[0].Score);   // 50 + 20 + 20 + 10
            Assert.Equal("ok", result.Matches[1].Student.Id);
            Assert.Equal(MatchingService.CategoryPoints, result.Matches[1].Score);
        }

        [Fact]
        public async Task FindMatches_SharedSlotsBreakTies()
        {
            _skills.Skills.AddRange(new[]
            {
                NewSkill(1, "me", "Guitar", "Music & Audio", type: SkillOptions.Learn),
                NewSkill(2, "anna", "Guitar", "Music & Audio"),
                NewSkill(3, "zoe", "Guitar", "Music & Audio"),
            });
            _availability.Slots["me"] = new() { "Weekday evenings" };
            _availability.Slots["zoe"] = new() { "Weekday evenings" };

            var result = await Create("me", "anna", "zoe").FindMatchesAsync("me");

            Assert.Equal("zoe", result.Matches[0].Student.Id); // same subject score, but free at the same time
        }

        [Fact]
        public async Task FindMatches_NoLearningWishes_ReturnsNothing()
        {
            _skills.Skills.Add(NewSkill(1, "x", "Guitar", "Music & Audio"));

            var result = await Create("me", "x").FindMatchesAsync("me");

            Assert.Equal(0, result.WantedCount);
            Assert.Empty(result.Matches);
        }

        [Fact]
        public async Task FindMatches_IgnoresOwnSkills_AndPeopleWhoOnlyWantToLearn()
        {
            _skills.Skills.AddRange(new[]
            {
                NewSkill(1, "me", "Guitar", "Music & Audio", type: SkillOptions.Learn),
                NewSkill(2, "me", "Guitar Lessons", "Music & Audio"),
                NewSkill(3, "other", "Guitar", "Music & Audio", type: SkillOptions.Learn),
            });

            var result = await Create("me", "other").FindMatchesAsync("me");

            Assert.Empty(result.Matches);
        }
    }
}
