using System.Text;

using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Infrastructure.Messaging;

namespace AeroUrl.UnitTests.Messaging
{
    public class ClickEventChannelTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void TryEnqueue_BelowCapacity_Accepts()
        {
            ClickEventChannel channel = new ClickEventChannel(capacity: 2);

            Assert.True(channel.TryEnqueue(NewEvent()));
            Assert.True(channel.TryEnqueue(NewEvent()));
            Assert.Equal(0, channel.TakeDroppedCount());
        }

        [Fact]
        public void TryEnqueue_Full_DropsWithoutWaitingAndCountsIt()
        {
            ClickEventChannel channel = new ClickEventChannel(capacity: 2);
            channel.TryEnqueue(NewEvent());
            channel.TryEnqueue(NewEvent());

            Assert.False(channel.TryEnqueue(NewEvent()));
            Assert.False(channel.TryEnqueue(NewEvent()));

            Assert.Equal(2, channel.TakeDroppedCount());

            // The count restarts after being read, so each warning reports only new drops.
            Assert.Equal(0, channel.TakeDroppedCount());
        }

        [Fact]
        public void TryEnqueue_AfterReading_AcceptsAgain()
        {
            ClickEventChannel channel = new ClickEventChannel(capacity: 1);
            channel.TryEnqueue(NewEvent());

            Assert.True(channel.Reader.TryRead(out _));
            Assert.True(channel.TryEnqueue(NewEvent()));
        }

        [Fact]
        public void Serializer_RoundTrip_KeepsOnlyTheThreeFields()
        {
            ClickEvent original = new ClickEvent(Guid.CreateVersion7(Now), "nTIB08", Now);

            byte[] body = ClickEventSerializer.Serialize(original);
            string json = Encoding.UTF8.GetString(body);

            Assert.True(ClickEventSerializer.TryDeserialize(body, out ClickEvent? parsed));
            Assert.Equal(original.EventId, parsed!.EventId);
            Assert.Equal("nTIB08", parsed.ShortCode);
            Assert.Equal(Now, parsed.OccurredAt);
            Assert.Equal(
                "{\"eventId\":\"" + original.EventId + "\",\"shortCode\":\"nTIB08\",\"occurredAt\":\"2026-01-15T12:00:00+00:00\"}",
                json);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("{}")]
        [InlineData("{\"eventId\":\"00000000-0000-0000-0000-000000000000\",\"shortCode\":\"abc\",\"occurredAt\":\"2026-01-15T12:00:00Z\"}")]
        [InlineData("{\"eventId\":\"0193b2c4-0000-7000-8000-000000000000\",\"shortCode\":\"\",\"occurredAt\":\"2026-01-15T12:00:00Z\"}")]
        [InlineData("{\"eventId\":\"0193b2c4-0000-7000-8000-000000000000\",\"shortCode\":\"abc\"}")]
        public void Serializer_InvalidBody_ReturnsFalse(string body)
        {
            Assert.False(ClickEventSerializer.TryDeserialize(Encoding.UTF8.GetBytes(body), out _));
        }

        private static ClickEvent NewEvent()
        {
            return new ClickEvent(Guid.NewGuid(), "abc123", Now);
        }
    }
}