namespace AeroUrl.IntegrationTests.Api
{
    // Real PostgreSQL and Redis, but RabbitMQ points to a closed port, as if it were down.
    public class RabbitMqDownApiFactory : ApiFactory
    {
        protected override bool StartsRabbitMq
        {
            get { return false; }
        }
    }
}