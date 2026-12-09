namespace AppHost;

internal static class RabbitMqEnvironmentExtensions
{
    /// <summary>
    /// Infra.Messaging reads RabbitMQ as separate RABBITMQ_* variables (Infra/Extensions/ConfigurationExtensions),
    /// not as a connection string, so the broker's host, port and credentials are passed one by one.
    /// </summary>
    public static IResourceBuilder<T> WithRabbitMq<T>(
        this IResourceBuilder<T> builder,
        IResourceBuilder<RabbitMQServerResource> rabbitmq,
        EndpointReference tcp)
        where T : IResourceWithEnvironment =>
        builder
            .WithEnvironment("RABBITMQ_HOST", ReferenceExpression.Create($"{tcp.Property(EndpointProperty.Host)}"))
            .WithEnvironment("RABBITMQ_PORT", ReferenceExpression.Create($"{tcp.Property(EndpointProperty.Port)}"))
            .WithEnvironment("RABBITMQ_USER", rabbitmq.Resource.UserNameReference)
            .WithEnvironment("RABBITMQ_PASSWORD", ReferenceExpression.Create($"{rabbitmq.Resource.PasswordParameter}"));
}
