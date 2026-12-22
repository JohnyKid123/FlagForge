using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using FlagForge.Application.Abstractions;

namespace FlagForge.Infrastructure.Streaming;

public sealed class FlagChangeBroadcaster : IFlagChangeBroadcaster
{
    private readonly ConcurrentDictionary<Guid, Subscription> _subscriptions = new();

    public int SubscriberCount => _subscriptions.Count;

    public void Publish(FlagChangeEvent changeEvent)
    {
        foreach (var subscription in _subscriptions.Values)
        {
            if (string.Equals(subscription.Environment, changeEvent.Environment, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(subscription.Environment, "*", StringComparison.Ordinal))
            {
                subscription.Channel.Writer.TryWrite(changeEvent);
            }
        }
    }

    public async IAsyncEnumerable<FlagChangeEvent> SubscribeAsync(
        string environment,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<FlagChangeEvent>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        var subscription = new Subscription(environment, channel);
        _subscriptions[id] = subscription;

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return item;
            }
        }
        finally
        {
            _subscriptions.TryRemove(id, out _);
            channel.Writer.TryComplete();
        }
    }

    private sealed record Subscription(string Environment, Channel<FlagChangeEvent> Channel);
}
