using SharpPcap;
using SharpPcap.LibPcap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;

namespace TrafficWatch.Services.Detail
{/// <summary>
/// Capture Traffic Procsses
/// </summary>
    public class CaptureManager
    {
        /// <summary>
        /// Store packets captured into <see cref="UDMap"/>
        /// </summary>
        /// <param name="udMap">Storage</param>
        public CaptureManager(UDMap udMap)
        {
            uploadDownloadMap = udMap;
        }

        /// <summary>
        /// Start the capture threads. This function cost several minutes.
        /// </summary>
        /// <returns>True, success. False, maybe need Winpcap.</returns>
        internal bool InitAndStart(CancellationToken token, StartupStatus status)
        {
            lock (lockDevices)
            {
                if (started) return true;
                try
                {
                    token.ThrowIfCancellationRequested();
                    status.Phase("npcap-enumeration");
                    devices = CaptureDeviceList.Instance;
                    token.ThrowIfCancellationRequested();
                    if (devices == null) throw new InvalidOperationException("No capture device list.");
                    status.Phase("network-addresses", $"enumerated={devices.Count}");
                    RefreshNetworkStructure();
                    token.ThrowIfCancellationRequested();
                    RestartDevices(token, status);
                    token.ThrowIfCancellationRequested();
                    // A genuinely disconnected adapter is not a broken capture driver.
                    // Stay subscribed to address changes so capture resumes when a link returns.
                    if (openedDevices.Count == 0 && !ConnectivityMonitor.CanStartCapture(0, ConnectivityMonitor.HasNetworkLink()))
                        return false;
                    status.Phase("capture-ready", $"opened={openedDevices.Count}");
                    started = true;
                    NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
                    return true;
                }
                catch (Exception ex)
                {
                    status.Error(ErrorCategory(ex));
                    System.Diagnostics.Trace.TraceError("TrafficWatch capture initialization: {0}", ex.GetType().Name);
                    StopLocked();
                    return false;
                }
            }
        }

        public void Stop()
        {
            // Prevent new refresh jobs immediately, even when a native call holds lockDevices.
            Interlocked.Exchange(ref stopRequested, 1);
            lock (lockDevices) StopLocked();
        }

        private void StopLocked()
        {
            NetworkChange.NetworkAddressChanged -= NetworkChange_NetworkAddressChanged;
            started = false;
            delayRunManager.RemoveMission(RefreshDeviceList);
            foreach (var device in openedDevices.ToArray()) StopDevice(device);
            openedDevices.Clear();
        }

        private void NetworkChange_NetworkAddressChanged(object sender, EventArgs e)
        {
            if (Volatile.Read(ref stopRequested) == 0)
                delayRunManager.RunAfter(RefreshDeviceList, 5000);
        }

        private static string ErrorCategory(Exception ex)
        {
            // Derive conventional error categories in memory; never record messages.
            return ex switch
            {
                UnauthorizedAccessException => "access-denied",
                DllNotFoundException => "native-library-not-found",
                BadImageFormatException => "native-library-invalid",
                _ when ex.Message.Contains("access denied", StringComparison.OrdinalIgnoreCase) ||
                       ex.Message.Contains("permission denied", StringComparison.OrdinalIgnoreCase) => "access-denied",
                _ when ex.Message.Contains("no such device", StringComparison.OrdinalIgnoreCase) => "device-unavailable",
                _ => ex.GetType().Name
            };
        }

        private static bool Disconnected(uint flags) => (flags & 0x30u) == 0x20u; // PCAP_IF_CONNECTION_STATUS_DISCONNECTED

        private void RestartDevices(CancellationToken token = default, StartupStatus? status = null)
        {
            int skipped = 0, attempted = 0, failures = 0;
            string lastError = "";
            var available = devices.OfType<LibPcapLiveDevice>().ToArray();
            // PCAP connection status explicitly disconnected is safe to skip.
            // Unknown status remains eligible (older WinPcap/Npcap versions may omit the flag).
            var eligible = available.Where(d => !d.Loopback && !Disconnected(d.Flags))
                                    .OrderByDescending(d => d.Addresses.Any(a => a.Addr?.ipAddress?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork))
                                    .ToArray();
            skipped = available.Length - eligible.Length;
            foreach (var device in eligible)
            {
                token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref stopRequested) != 0) break;
                attempted++;
                status?.Phase("adapter-open", $"total={available.Length};skipped={skipped};attempted={attempted};opened={openedDevices.Count};failed={failures}");
                try { StartDevice(device, token, status); }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    failures++;
                    lastError = ErrorCategory(ex);
                    System.Diagnostics.Trace.TraceWarning("TrafficWatch adapter unavailable: {0}", lastError);
                }
            }
            status?.Phase("adapter-results", $"total={available.Length};skipped={skipped};attempted={attempted};opened={openedDevices.Count};failed={failures};last_error={lastError}");
        }
        private void RefreshDeviceList()
        {
            lock (lockDevices)
            {
                if (!started || Volatile.Read(ref stopRequested) != 0) return;
                try
                {
                    foreach (var device in openedDevices.ToArray()) StopDevice(device);
                    openedDevices.Clear();
                    devices.Refresh();
                    RefreshNetworkStructure();
                    RestartDevices();
                }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("TrafficWatch capture refresh: {0}", ex.GetType().Name); }
            }
        }
        private void RefreshNetworkStructure()
        {
            List<Network> networks = new List<Network>();
            // Use the address and mask already returned by pcap_findalldevs; a
            // second Windows interface enumeration can block and is not required.
            foreach (var device in devices.OfType<LibPcapLiveDevice>().Where(d => !d.Loopback && !Disconnected(d.Flags)))
            {
                foreach (var address in device.Addresses)
                {
                    var ip = address.Addr?.ipAddress;
                    var mask = address.Netmask?.ipAddress;
                    if (ip?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                        mask?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        networks.Add(new Network(ip, mask));
                    }
                }
            }
            // Some driver versions omit masks. Preserve the existing OS-based fallback,
            // but only when pcap returned no usable network definitions.
            if (networks.Count == 0)
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback || adapter.OperationalStatus != OperationalStatus.Up ||
                        !adapter.Supports(NetworkInterfaceComponent.IPv4)) continue;
                    foreach (var address in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (address.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                            address.IPv4Mask != null)
                            networks.Add(new Network(address.Address, address.IPv4Mask));
                    }
                }
            }
            if (networks.Count == 0) throw new InvalidOperationException("No usable IPv4 network definitions.");
            networkStructure.RefreshNetworkStructure(networks);
        }
        private void StopDevice(ICaptureDevice device)
        {
            device.OnPacketArrival -= I_OnPacketArrival;
            try { if (device.Started) device.StopCapture(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("TrafficWatch capture stop: {0}", ex.GetType().Name); }
            try { device.Close(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("TrafficWatch capture close: {0}", ex.GetType().Name); }
            openedDevices.Remove(device);
        }

        private void StartDevice(ICaptureDevice device, CancellationToken token, StartupStatus? status)
        {
            if (openedDevices.Contains(device)) return;
            try
            {
                device.Open(DeviceModes.None);
                status?.Phase("adapter-start");
                token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref stopRequested) != 0) throw new OperationCanceledException();
                device.OnPacketArrival += I_OnPacketArrival;
                device.StartCapture();
                openedDevices.Add(device);
                token.ThrowIfCancellationRequested();
            }
            catch
            {
                StopDevice(device);
                throw;
            }
        }
        private void I_OnPacketArrival(object sender, PacketCapture e)
        {
            int len = 0;
            TCPUDP protocol = TCPUDP.TCP;
            PacketAddress address = Tool.GetPacketAddressFromRowPacket(e.GetPacket(), ref len, ref protocol);
            if (address != null && len != 0)
            {
                PacketFlow packetFlow = networkStructure.GetPacketFlow(address);
                packetFlow.protocol = protocol;
                uploadDownloadMap.AddPacket(packetFlow, len);
            }
        }

        private CaptureDeviceList devices;
        private object lockDevices = new object();
        private bool started = false;
        private int stopRequested;
        private readonly HashSet<ICaptureDevice> openedDevices = new HashSet<ICaptureDevice>();

        private NetworkStructure networkStructure = new NetworkStructure(new List<Network>());
        private DelayRunManager delayRunManager = new DelayRunManager();
        private UDMap uploadDownloadMap;

    }
}
