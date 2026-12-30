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
        public bool InitAndStart(CancellationToken token = default)
        {
            lock (lockDevices)
            {
                if (started) return true;
                try
                {
                    token.ThrowIfCancellationRequested();
                    devices = CaptureDeviceList.Instance;
                    token.ThrowIfCancellationRequested();
                    if (devices == null) return false;
                    RefreshNetworkStructure();
                    token.ThrowIfCancellationRequested();
                    RestartDevices(token);
                    token.ThrowIfCancellationRequested();
                    if (openedDevices.Count == 0) return false;
                    started = true;
                    NetworkChange.NetworkAddressChanged += NetworkChange_NetworkAddressChanged;
                    return true;
                }
                catch (Exception ex)
                {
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

        private void RestartDevices(CancellationToken token = default)
        {
            foreach (ICaptureDevice device in devices)
            {
                token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref stopRequested) != 0) break;
                if (device is not LibPcapLiveDevice) continue;
                try { StartDevice(device, token); }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    // A disabled/unusable adapter must not discard working adapters.
                    System.Diagnostics.Trace.TraceWarning("TrafficWatch adapter unavailable: {0}", ex.GetType().Name);
                }
            }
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
            NetworkInterface[] networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
            foreach (NetworkInterface adapter in networkInterfaces)
            {
                if (adapter.Supports(NetworkInterfaceComponent.IPv4))
                {
                    IPInterfaceProperties properties = adapter.GetIPProperties();
                    if (properties.UnicastAddresses.Count > 0)
                    {
                        foreach (UnicastIPAddressInformation oneAddress in properties.UnicastAddresses)
                        {
                            if (oneAddress.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            {
                                if (oneAddress.IPv4Mask != null)
                                {
                                    networks.Add(new Network(oneAddress.Address, oneAddress.IPv4Mask));
                                    Console.WriteLine(adapter.Name);
                                    Console.WriteLine(oneAddress.Address);

                                    uint d = BitConverter.ToUInt32(oneAddress.IPv4Mask.GetAddressBytes(), 0);
                                    Console.WriteLine(oneAddress.IPv4Mask + " " + d + " " + BitConverter.ToString(BitConverter.GetBytes(d)) + "\n");
                                }
                            }
                        }
                    }
                }
            }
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

        private void StartDevice(ICaptureDevice device, CancellationToken token)
        {
            if (openedDevices.Contains(device)) return;
            try
            {
                device.Open(DeviceModes.None);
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
