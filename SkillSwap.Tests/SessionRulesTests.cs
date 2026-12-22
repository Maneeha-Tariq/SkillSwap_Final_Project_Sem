using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Services;
using static SkillSwap.Tests.TestData;

namespace SkillSwap.Tests
{
    public class SessionRulesTests
    {
        private static readonly DateTime Now = new(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = Now.AddDays(1);

        [Fact]
        public void ValidateProposal_ValidInput_ReturnsNull() =>
            Assert.Null(SessionRules.ValidateProposal(NewRequest(), "ali", Later, 60, Now));

        [Fact]
        public void ValidateProposal_StrangerIsRejected() =>
            Assert.NotNull(SessionRules.ValidateProposal(NewRequest(), "eve", Later, 60, Now));

        [Theory]
        [InlineData(RequestStatus.Pending)]
        [InlineData(RequestStatus.Declined)]
        [InlineData(RequestStatus.Cancelled)]
        public void ValidateProposal_RequestMustBeAccepted(string status) =>
            Assert.NotNull(SessionRules.ValidateProposal(NewRequest(status: status), "ali", Later, 60, Now));

        [Fact]
        public void ValidateProposal_PastOrTooSoonIsRejected()
        {
            Assert.NotNull(SessionRules.ValidateProposal(NewRequest(), "ali", Now.AddDays(-1), 60, Now));
            Assert.NotNull(SessionRules.ValidateProposal(NewRequest(), "ali", Now.AddMinutes(1), 60, Now));
        }

        [Theory]
        [InlineData(10)]
        [InlineData(241)]
        public void ValidateProposal_DurationOutOfRangeIsRejected(int minutes) =>
            Assert.NotNull(SessionRules.ValidateProposal(NewRequest(), "ali", Later, minutes, Now));

        [Fact]
        public void OtherParty_ReturnsTheOtherStudent()
        {
            Assert.Equal("sara", SessionRules.OtherParty(NewRequest(), "ali"));
            Assert.Equal("ali", SessionRules.OtherParty(NewRequest(), "sara"));
        }

        [Fact]
        public void CanConfirm_OnlyTheOtherStudentAndOnlyWhenProposed()
        {
            var proposed = NewSession(SessionStatus.Proposed, proposedBy: "ali");

            Assert.True(SessionRules.CanConfirm(proposed, "sara", NewRequest()));
            Assert.False(SessionRules.CanConfirm(proposed, "ali", NewRequest()));   // proposer cannot confirm own proposal
            Assert.False(SessionRules.CanConfirm(proposed, "eve", NewRequest()));
            Assert.False(SessionRules.CanConfirm(NewSession(SessionStatus.Scheduled), "sara", NewRequest()));
        }

        [Theory]
        [InlineData(SessionStatus.Proposed, true)]
        [InlineData(SessionStatus.Scheduled, true)]
        [InlineData(SessionStatus.Completed, false)]
        [InlineData(SessionStatus.Cancelled, false)]
        public void CanCancel_OnlyOpenSessions(string status, bool expected)
        {
            Assert.Equal(expected, SessionRules.CanCancel(NewSession(status), "sara", NewRequest()));
            Assert.False(SessionRules.CanCancel(NewSession(status), "eve", NewRequest()));
        }

        [Fact]
        public void CanComplete_OnlyScheduledAndOnlyParticipants()
        {
            var session = NewSession(SessionStatus.Scheduled, at: Now);

            Assert.True(SessionRules.CanComplete(session, "ali", NewRequest(), Now.AddMinutes(-1)));
            Assert.True(SessionRules.CanComplete(session, "ali", NewRequest(), Now));
            Assert.False(SessionRules.CanComplete(NewSession(SessionStatus.Proposed, at: Now), "ali", NewRequest(), Now.AddHours(1)));
            Assert.False(SessionRules.CanComplete(session, "eve", NewRequest(), Now.AddHours(1)));
        }

        [Fact]
        public void ValidateRating_Rules()
        {
            var done = NewSession(SessionStatus.Completed);

            Assert.Null(SessionRules.ValidateRating(done, NewRequest(), "ali", 5, alreadyRated: false));
            Assert.NotNull(SessionRules.ValidateRating(NewSession(SessionStatus.Scheduled), NewRequest(), "ali", 5, false));
            Assert.NotNull(SessionRules.ValidateRating(done, NewRequest(), "eve", 5, false));
            Assert.NotNull(SessionRules.ValidateRating(done, NewRequest(), "ali", 5, alreadyRated: true));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        [InlineData(-3)]
        public void ValidateRating_StarsMustBeOneToFive(int stars) =>
            Assert.NotNull(SessionRules.ValidateRating(NewSession(SessionStatus.Completed), NewRequest(), "ali", stars, false));

        [Fact]
        public void Average_RoundsToOneDecimal_AndHandlesEmpty()
        {
            Assert.Equal(0, SessionRules.Average(Array.Empty<int>()));
            Assert.Equal(4.7, SessionRules.Average(new[] { 5, 5, 4 }));
            Assert.Equal(3, SessionRules.Average(new[] { 3 }));
        }

        [Fact]
        public void CanJoinCall_OnlyConfirmedSessions_InsideTheTimeWindow_ForParticipants()
        {
            var start = Now.AddHours(2);
            var session = NewSession(SessionStatus.Scheduled, at: start);
            session.DurationMinutes = 60;

            Assert.False(SessionRules.CanJoinCall(session, "ali", NewRequest(), start.AddMinutes(-16)));   // too early
            Assert.True(SessionRules.CanJoinCall(session, "ali", NewRequest(), start.AddMinutes(-15)));    // opens 15 min before
            Assert.True(SessionRules.CanJoinCall(session, "sara", NewRequest(), start.AddMinutes(90)));    // still open after the end
            Assert.False(SessionRules.CanJoinCall(session, "ali", NewRequest(), start.AddMinutes(121)));   // closed 1h after the end
            Assert.False(SessionRules.CanJoinCall(session, "eve", NewRequest(), start));                   // outsider
            Assert.False(SessionRules.CanJoinCall(NewSession(SessionStatus.Proposed, at: start), "ali", NewRequest(), start));
            Assert.False(SessionRules.CanJoinCall(NewSession(SessionStatus.Cancelled, at: start), "ali", NewRequest(), start));
        }
    }
}
