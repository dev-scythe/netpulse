using System.Net.NetworkInformation;

namespace NetPulse;

/// <summary>Measures aggregate IP traffic on active, non-loopback, non-tunnel interfaces.</summary>
public sealed class TrafficSampler
{
    private long? _previousReceived;
    private long? _previousSent;
    private DateTimeOffset? _previousAt;
    private NetworkInterface[] _interfaces = Array.Empty<NetworkInterface>();
    private DateTimeOffset _interfacesRefreshAt;

    public TrafficSample Sample(DateTimeOffset now)
    {
        var (received, sent) = ReadCounters(now);
        if (_previousReceived is null || _previousSent is null || _previousAt is null)
        {
            _previousReceived = received;
            _previousSent = sent;
            _previousAt = now;
            return new TrafficSample(now, 0, 0);
        }

        var elapsed = (now - _previousAt.Value).TotalSeconds;
        var receivedDelta = received >= _previousReceived.Value ? received - _previousReceived.Value : 0;
        var sentDelta = sent >= _previousSent.Value ? sent - _previousSent.Value : 0;
        _previousReceived = received;
        _previousSent = sent;
        _previousAt = now;

        return elapsed <= 0
            ? new TrafficSample(now, 0, 0)
            : new TrafficSample(now, receivedDelta / elapsed, sentDelta / elapsed);
    }

    private (long Received, long Sent) ReadCounters(DateTimeOffset now)
    {
        if (_interfaces.Length == 0 || now >= _interfacesRefreshAt)
        {
            try
            {
                _interfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(item => item.OperationalStatus == OperationalStatus.Up &&
                        item.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
                    .ToArray();
            }
            catch (NetworkInformationException)
            {
                _interfaces = Array.Empty<NetworkInterface>();
            }
            _interfacesRefreshAt = now.AddSeconds(15);
        }

        long received = 0;
        long sent = 0;
        foreach (var networkInterface in _interfaces)
        {
            try
            {
                var statistics = networkInterface.GetIPStatistics();
                received = SaturatingAdd(received, Math.Max(0, statistics.BytesReceived));
                sent = SaturatingAdd(sent, Math.Max(0, statistics.BytesSent));
            }
            catch (NetworkInformationException) { }
            catch (NotSupportedException) { }
            catch (InvalidOperationException) { }
        }
        return (received, sent);
    }

    private static long SaturatingAdd(long left, long right) =>
        right > long.MaxValue - left ? long.MaxValue : left + right;
}
