using HorrorGame.UI;
using Xunit;

namespace Tests.Core
{
    public sealed class IntroPrologueLogicTests
    {
        [Fact]
        public void TryStart_AdvancesThroughSlidesAndCompletes()
        {
            var logic = new IntroPrologueLogic();
            Assert.True(logic.TryStart());
            Assert.True(logic.IsActive);
            Assert.Equal(0, logic.CurrentIndex);

            logic.Advance();
            Assert.Equal(1, logic.CurrentIndex);
            logic.Advance();
            logic.Advance();
            logic.Advance();

            Assert.False(logic.IsActive);
            Assert.True(logic.IsCompleted);
            Assert.False(logic.TryStart());
        }

        [Fact]
        public void RestoreStateJson_PreventsReplayWhenAlreadyCompleted()
        {
            var logic1 = new IntroPrologueLogic();
            logic1.TryStart();
            logic1.Skip();
            string saved = logic1.CaptureStateJson();

            var logic2 = new IntroPrologueLogic();
            logic2.RestoreStateJson(saved);
            Assert.True(logic2.IsCompleted);
            Assert.False(logic2.TryStart());
        }
    }
}
