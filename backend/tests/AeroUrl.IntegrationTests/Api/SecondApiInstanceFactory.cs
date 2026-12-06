namespace AeroUrl.IntegrationTests.Api
{
    // A second Api instance using the PostgreSQL, Redis and RabbitMQ of the first one, as behind the load balancer.
    // It starts no container of its own: create it after the first factory is initialized.
    public class SecondApiInstanceFactory : ApiFactory
    {
        private readonly ApiFactory _first;

        public SecondApiInstanceFactory(ApiFactory first)
        {
            _first = first;
        }

        public override string PostgresConnectionString
        {
            get { return _first.PostgresConnectionString; }
        }

        public override string RedisConnectionString
        {
            get { return _first.RedisConnectionString; }
        }

        public override string RabbitMqConnectionString
        {
            get { return _first.RabbitMqConnectionString; }
        }
    }
}