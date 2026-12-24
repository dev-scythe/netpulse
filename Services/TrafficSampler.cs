using System.Net.NetworkInformation;

namespace NetPulse;

/// <summary>
/// Measures aggregate IP traffic on active, non-loopback interfaces.
/// Rates are calculated from byte-counter deltas, not from an internet speed test.
/// </summary>
public sealed class TrafficSampler
{
    private long? _previousReceived;
    private long? _previousSent;
    private DateTimeOffset? _previousAt;

    public TrafficSample Sample(DateTimeOffset now)
    {
        var (received, sent) = ReadCounters();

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

        if (elapsed <= 0)
            return new TrafficSample(now, 0, 0);

        return new TrafficSample(
            now,
            receivedDelta / elapsed,
            sentDelta / elapsed);
    }

    private static (long Received, long Sent) ReadCounters()
    {
        long received = 0;
        long sent = 0;

        NetworkInterface[] interfaces;
        try
        {
            interfaces = NetworkInterface.GetAllNetworkInterfaces();
        }
        catch (NetworkInformationException)
        {
            return (0, 0);
        }

        foreach (var networkInterface in interfaces)
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up ||
                networkInterface.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            try
            {
                var statistics = networkInterface.GetIPStatistics();
                received = SaturatingAdd(received, Math.Max(0, statistics.BytesReceived));
                sent = SaturatingAdd(sent, Math.Max(0, statistics.BytesSent));
            }
            catch (NetworkInformationException)
            {
                // An adapter can disappear between enumeration and reading its counters.
            }
            catch (NotSupportedException)
            {
                // Ignore an adapter whose statistics are not exposed by the current driver.
            }
        }

        return (received, sent);
    }

    private static long SaturatingAdd(long left, long right)
    {
        if (right > long.MaxValue - left)
            return long.MaxValue;

        return left + right;
    }
}
