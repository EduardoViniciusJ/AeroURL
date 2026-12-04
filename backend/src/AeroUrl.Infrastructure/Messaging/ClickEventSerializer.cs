using System.Text.Json;

using AeroUrl.Application.Abstractions.Messaging;

namespace AeroUrl.Infrastructure.Messaging
{
    // The message body: {"eventId":"...","shortCode":"...","occurredAt":"..."} (T22).
    public static class ClickEventSerializer
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public static byte[] Serialize(ClickEvent clickEvent)
        {
            return JsonSerializer.SerializeToUtf8Bytes(clickEvent, Options);
        }

        // Returns false for a body that is not a valid click event (the Worker sends it to the dead letter queue).
        public static bool TryDeserialize(ReadOnlySpan<byte> body, out ClickEvent? clickEvent)
        {
            clickEvent = null;

            try
            {
                ClickEvent? parsed = JsonSerializer.Deserialize<ClickEvent>(body, Options);

                if (parsed is null
                    || parsed.EventId == Guid.Empty
                    || string.IsNullOrWhiteSpace(parsed.ShortCode)
                    || parsed.OccurredAt == default)
                {
                    return false;
                }

                clickEvent = parsed;

                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}