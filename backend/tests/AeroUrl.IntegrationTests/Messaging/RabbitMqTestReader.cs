using AeroUrl.Infrastructure.Messaging;

using RabbitMQ.Client;

namespace AeroUrl.IntegrationTests.Messaging
{
    // Reads messages straight from a RabbitMQ queue, so tests check what was really published.
    public static class RabbitMqTestReader
    {
        // Waits until the queue has at least "expected" messages (or the timeout ends) and takes them all.
        public static async Task<List<BasicGetResult>> TakeAsync(string connectionString, string queue, int expected, TimeSpan timeout)
        {
            ConnectionFactory factory = new ConnectionFactory { Uri = new Uri(connectionString) };
            List<BasicGetResult> messages = new List<BasicGetResult>();
            DateTime deadline = DateTime.UtcNow + timeout;

            await using (IConnection connection = await factory.CreateConnectionAsync())
            await using (IChannel channel = await connection.CreateChannelAsync())
            {
                // The publisher creates the queues on its first message; declaring here too avoids reading too early.
                await ClickEventTopology.DeclareAsync(channel, CancellationToken.None);

                while (messages.Count < expected && DateTime.UtcNow < deadline)
                {
                    BasicGetResult? message = await channel.BasicGetAsync(queue, autoAck: true);

                    if (message is null)
                    {
                        await Task.Delay(100);
                        continue;
                    }

                    messages.Add(message);
                }

                // Whatever else arrived: proves no extra message was published.
                BasicGetResult? extra;

                while ((extra = await channel.BasicGetAsync(queue, autoAck: true)) is not null)
                {
                    messages.Add(extra);
                }
            }

            return messages;
        }
    }
}