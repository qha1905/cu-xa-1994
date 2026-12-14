using HorrorGame.UI;
using Xunit;

namespace HorrorGame.Tests.UI
{
    public sealed class SubtitleLogicTests
    {
        [Fact]
        public void EnqueueAndTick_AdvancesThroughQueueAndClearsAtEnd()
        {
            SubtitleLogic logic = new SubtitleLogic();

            logic.Enqueue("Hải", "Dòng 1", 2.0f);
            logic.Enqueue("Bà Tư", "Dòng 2", 1.5f);

            Assert.True(logic.HasActiveSubtitle);
            Assert.Equal("Hải", logic.CurrentSpeaker);
            Assert.Equal("Dòng 1", logic.CurrentText);
            Assert.Equal(1, logic.QueuedCount);

            logic.Tick(1.2f);
            Assert.Equal("Dòng 1", logic.CurrentText);

            logic.Tick(1.0f);
            Assert.Equal("Bà Tư", logic.CurrentSpeaker);
            Assert.Equal("Dòng 2", logic.CurrentText);
            Assert.Equal(0, logic.QueuedCount);

            logic.Tick(1.6f);
            Assert.False(logic.HasActiveSubtitle);
            Assert.Equal(string.Empty, logic.CurrentText);
        }

        [Fact]
        public void EnqueueWithInterrupt_ReplacesActiveAndClearsQueue()
        {
            SubtitleLogic logic = new SubtitleLogic();
            logic.Enqueue("Hải", "Độc thoại", 3.0f);
            logic.Enqueue("Hải", "Chờ sau", 3.0f);

            logic.Enqueue("Bé Út", "Anh Hải ơi...", 2.0f, interrupt: true);

            Assert.Equal("Bé Út", logic.CurrentSpeaker);
            Assert.Equal("Anh Hải ơi...", logic.CurrentText);
            Assert.Equal(0, logic.QueuedCount);

            logic.Clear();
            Assert.False(logic.HasActiveSubtitle);
        }
    }
}
