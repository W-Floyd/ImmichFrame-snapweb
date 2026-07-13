using System.Collections.Concurrent;
using System.Threading.Channels;

namespace ImmichFrame.WebApi.Helpers;

public class ConfigChangeNotifier
{
    private readonly ConcurrentDictionary<string, Channel<string>> _channels = new();

    public (string id, ChannelReader<string> reader) Subscribe()
    {
        var id = Guid.NewGuid().ToString();
        var channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        _channels[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(string id)
    {
        if (_channels.TryRemove(id, out var channel))
            channel.Writer.TryComplete();
    }

    public void NotifyAll()
    {
        foreach (var channel in _channels.Values)
            channel.Writer.TryWrite("config-updated");
    }
}
