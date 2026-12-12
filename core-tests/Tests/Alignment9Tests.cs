using Awakening.Core.Rules;
using Xunit;

namespace Awakening.Core.Tests
{
    public class Alignment9Tests
    {
        [Theory]
        [InlineData("normal", 4, false)]
        [InlineData("normal", 7, true)]
        [InlineData("normal", 196, true)]
        [InlineData("normal", 200, true)]
        [InlineData("normal", 203, false)]
        [InlineData("normal", 208, true)]
        [InlineData("easy", 4, true)]
        [InlineData("easy", 7, false)]
        [InlineData("hard", 4, true)]
        [InlineData("hard", 7, false)]
        public void RandomChecksFollowTheDifficultyAndSwitchAtAlignment(string difficulty, int month, bool rolls)
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState(difficulty, "cadence"), "africa").State;
            s.ElapsedMonths = month;
            // A single eligible cell, outside the 12-month opportunity roll. A miss also consumes a draw.
            uint before = s.RngState;
            Director.Tick(s);
            Assert.Equal(rolls, s.RngState != before);
        }

        [Fact]
        public void ValeCanStillOpenAnInquiryBetweenRandomChecks()
        {
            var s = EngineTests.Start();
            s.InspectorRegion = "africa";
            s.InspectorDue = s.ElapsedMonths = 13;
            Director.Tick(s);
            Assert.NotNull(s.Regions["africa"].Threat);
        }
    }
}
