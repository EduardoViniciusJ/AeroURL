namespace AeroUrl.Infrastructure.Messaging
{
    public class RabbitMqOptions
    {
        // amqp://user:password@host:5672/ — read from ConnectionStrings:RabbitMq (user-secrets).
        public Uri ConnectionUri { get; set; } = null!;

        // Name shown in the RabbitMQ management page, e.g. "aerourl-api".
        public string ClientName { get; set; } = "aerourl";
    }
}