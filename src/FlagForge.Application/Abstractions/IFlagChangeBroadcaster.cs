namespace FlagForge.Application.Abstractions;

public interface IFlagChangeBroadcaster
{
    void Publish(FlagChangeEvent changeEvent);

    IAsyncEnumerable<FlagChangeEvent> SubscribeAsync(string environment, CancellationToken cancellationToken);

    int SubscriberCount { get; }
}
