using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace H.Center;

/// <summary>Opt-in discovery. Only the public certificate fingerprint is sent for nearby pairing.</summary>
internal sealed class LanDiscovery : IAsyncDisposable
{
    internal const int Port = 17485;
    internal const string Query = "HSUITE_DISCOVER_1";
    private static readonly byte[] QueryBytes = Encoding.ASCII.GetBytes(Query);
    private static readonly byte[] NearbyQuery = Encoding.ASCII.GetBytes("HSUITE_DISCOVER_2");
    private readonly Socket socket;
    private readonly CancellationTokenSource life;
    private readonly Task worker;

    internal sealed record Scope(IPAddress Address, int Prefix, int InterfaceIndex)
    {
        internal uint Network => IPv4(Address) & Mask(Prefix);
        internal uint Broadcast => Network | ~Mask(Prefix);
        internal bool Accepts(IPAddress from, IPAddress destination, int receivingInterface)
        {
            if (receivingInterface != InterfaceIndex || !LinkWindow.PrivateIPv4(from) ||
                from.Equals(Address) || destination.AddressFamily != AddressFamily.InterNetwork)
                return false;
            uint source = IPv4(from);
            if ((source & Mask(Prefix)) != Network || source == Network || source == Broadcast)
                return false;
            uint dest = IPv4(destination);
            return destination.Equals(Address) || dest == Broadcast || dest == uint.MaxValue;
        }
    }

    private static uint IPv4(IPAddress address)
    {
        byte[] b = address.GetAddressBytes();
        return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    }
    private static uint Mask(int prefix) => uint.MaxValue << (32 - prefix);

    internal static Scope? Find(IPAddress address)
    {
        if (!LinkWindow.PrivateIPv4(address)) return null;
        var scopes = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                n.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet)
            .SelectMany(n => {
                var ip = n.GetIPProperties();
                return ip.UnicastAddresses.Where(a => a.Address.Equals(address) && a.PrefixLength is >= 1 and <= 30)
                    .Where(a => ip.UnicastAddresses.Count(u => u.Address.AddressFamily == AddressFamily.InterNetwork) == 1)
                    .Select(a => new Scope(address, a.PrefixLength, ip.GetIPv4Properties().Index));
            }).Distinct().ToArray();
        return scopes.Length == 1 ? scopes[0] : null;
    }

    internal static byte[]? Reply(Scope scope, IPAddress from, IPAddress destination, int receivingInterface, ReadOnlySpan<byte> request, string? fingerprint=null)
    {
        if (!scope.Accepts(from, destination, receivingInterface)) return null;
        if (request.SequenceEqual(QueryBytes))
            return Encoding.ASCII.GetBytes("HSUITE_FOUND_1|" + scope.Address + "|17484");
        if (request.SequenceEqual(NearbyQuery) && fingerprint is {Length:64})
            return Encoding.ASCII.GetBytes($"HSUITE_FOUND_2|{scope.Address}|17484|{fingerprint}");
        return null;
    }

    // One response per sender per 750 ms, <= 8 per second globally.
    // Bounded peer cache prevents unbounded memory use if a malicious LAN peer floods.
    internal sealed class Rate
    {
        private readonly Dictionary<IPAddress,long> peers = new();
        private long last = long.MinValue;
        internal bool Allow(IPAddress ip, long now)
        {
            if (last != long.MinValue && now - last < 125) return false;
            if (peers.TryGetValue(ip, out long previous) && now - previous < 750) return false;
            if (peers.Count >= 64)
            {
                foreach (var key in peers.Where(p => now - p.Value >= 750).Select(p => p.Key).ToArray())
                    peers.Remove(key);
                if (peers.Count >= 64) return false;
            }
            peers[ip] = last = now;
            return true;
        }
    }

    internal static LanDiscovery? Start(IPAddress address, CancellationToken lifetime, string fingerprint)
    {
        Scope? scope;
        try { scope = Find(address); }
        catch (NetworkInformationException) { return null; }
        if (scope == null || lifetime.IsCancellationRequested) return null;
        Socket? listener = null;
        try
        {
            listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
                { ExclusiveAddressUse = true };
            // Broadcast packets arrive at a wildcard bind on Windows. The packet's receiving
            // interface and destination are mandatory checks, not just its claimed source IP.
            listener.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.PacketInformation, true);
            // WinSock IP_UNICAST_IF (31) uses the network-byte-order interface index.
            // Find rejects multi-IPv4 adapters to make this interface select only the advertised IP.
            listener.SetSocketOption(SocketOptionLevel.IP, (SocketOptionName)31, IPAddress.HostToNetworkOrder(scope.InterfaceIndex));
            listener.Bind(new IPEndPoint(IPAddress.Any, Port));
            return new LanDiscovery(listener, scope, lifetime, fingerprint);
        }
        catch (SocketException) { listener?.Dispose(); return null; }
        catch (NotSupportedException) { listener?.Dispose(); return null; }
    }

    private LanDiscovery(Socket listener, Scope scope, CancellationToken lifetime, string fingerprint)
    {
        socket = listener;
        life = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        worker = Listen(scope, life.Token, fingerprint);
    }

    private async Task Listen(Scope scope, CancellationToken token, string fingerprint)
    {
        byte[] buffer = new byte[128];
        var rate = new Rate();
        var clock = Stopwatch.StartNew();
        try
        {
            while (!token.IsCancellationRequested)
            {
                SocketReceiveMessageFromResult packet;
                try
                {
                    packet = await socket.ReceiveMessageFromAsync(
                        buffer.AsMemory(), SocketFlags.None, new IPEndPoint(IPAddress.Any, 0), token).ConfigureAwait(false);
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.MessageSize) { continue; }
                if (packet.SocketFlags.HasFlag(SocketFlags.Truncated) ||
                    packet.RemoteEndPoint is not IPEndPoint remote || remote.Port == 0)
                    continue;
                var reply = Reply(scope, remote.Address, packet.PacketInformation.Address,
                    packet.PacketInformation.Interface, buffer.AsSpan(0, packet.ReceivedBytes), fingerprint);
                if (reply == null || !rate.Allow(remote.Address, clock.ElapsedMilliseconds))
                    continue;
                try { await socket.SendToAsync(reply.AsMemory(), SocketFlags.None, remote, token).ConfigureAwait(false); }
                catch (SocketException) { /* Network changed; no retry or fallback broadcast. */ }
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) { /* Discovery is optional; QR/manual are still available. */ }
    }

    public async ValueTask DisposeAsync()
    {
        life.Cancel();
        socket.Dispose();
        try { await worker.ConfigureAwait(false); }
        finally { life.Dispose(); }
    }
}
