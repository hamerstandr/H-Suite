using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace TrafficWatch.Services.Detail
{
    /// <summary>
    /// This class stores the relationships between process ID and socket address.
    /// These relationships are not real-time and not correct 100%. 
    /// Because the process sends or receives the packet first, but we capture the packet after. So the process may not be recorded any more by the OS when we call Windows API.
    /// </summary>
    public class PortProcessMap
    {
        private static PortProcessMap single;

        /// <summary>
        /// Single Instance
        /// </summary>
        /// <returns></returns>
        public static PortProcessMap GetInstance()
        {
            if (single == null)
            {
                single = new PortProcessMap();
            }
            return single;
        }

        /// <summary>
        /// Check whether this class is working.
        /// </summary>
        public bool Enabled
        {
            get
            {
                lock (timerLock)
                {
                    return timer.Enabled;
                }
            }
        }

        /// <summary>
        /// Let this class know that the object needs this class.
        /// </summary>
        /// <param name="customer">the object that needs this class</param>
        public void RegisterCustomer(object customer)
        {
            lock (timerLock)
            {
                Console.WriteLine("PortProessMap Add Customer");
                customers.Add(customer);
                CheckTimer();
            }
        }

        /// <summary>
        /// Let this class know that the object does not need this class any more.(Reduce the cost of CPU)
        /// </summary>
        /// <param name="customer">the object that does not need this class</param>
        public void UnRegisterCustomer(object customer)
        {
            lock (timerLock)
            {
                Console.WriteLine("PortProessMap Remove Customer");
                customers.Remove(customer);
                CheckTimer();
            }
        }

        private void CheckTimer()
        {
            Console.WriteLine("PortProcessMap CheckTimer count:" + customers.Count);
            if (customers.Count == 0)
            {
                timer.Enabled = false;
            }
            else
            {
                timer.Enabled = true;
            }
        }

        private PortProcessMap()
        {
            timer = new Timer
            {
                AutoReset = true,
                Interval = 100,
                Enabled = false
            };
            map = new Dictionary<Port, int>();
            currentMap = new Dictionary<Port, int>();
            activeProcessId = new HashSet<int>();
            timer.Elapsed += Timer_Elapsed;
        }

        /// <summary>
        /// Check whether the process has TCP connection or UDP connection.
        /// </summary>
        /// <param name="processId">Process ID</param>
        /// <returns></returns>
        public bool IsProcessHasConnect(int processId)
        {
            lock (mapLock)
            {
                return activeProcessId.Contains(processId);
            }
        }

        /// <summary>
        /// Get the process ID according to the specific socket address.
        /// </summary>
        /// <param name="p">Socket Address</param>
        /// <returns>Process ID. return -1 when we can't find the process ID. Maybe because the process release the TCP or UDP connection immediately.</returns>
        public int GetIPPortProcesId(Port p) => GetProcessObservation(p, out _, out _);

        // Existing historical mapping is retained for the floating monitor, but only a
        // fresh exact socket mapping can support an actionable identity in the settings table.
        internal int GetProcessObservation(Port p, out bool current, out DateTime observedUtc)
        {
            lock (mapLock)
            {
                current = false; observedUtc = DateTime.MinValue;
                if (map.TryGetValue(p, out int id))
                {
                    current = currentMap.TryGetValue(p, out int recent) && recent == id;
                    if (current) observedUtc = currentSnapshotUtc;
                    return id;
                }
                if (p.Clone() is Port wildcard)
                {
                    wildcard.ip = 0;
                    if (map.TryGetValue(wildcard, out id))
                    {
                        current = currentMap.TryGetValue(wildcard, out int recent) && recent == id;
                        if (current) observedUtc = currentSnapshotUtc;
                        return id;
                    }
                }
                return -1;
            }
        }

        private int pendingSnapshot;
        private void Timer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (System.Threading.Interlocked.Exchange(ref pendingSnapshot, 1) != 0) return;
            try
            {
                DateTime observedUtc = DateTime.UtcNow;
                List<TcpProcessRecord> tcps = PortProcessMapWrapper.GetAllTcpConnections();
                List<UdpProcessRecord> udps = PortProcessMapWrapper.GetAllUdpConnections();
                lock (mapLock)
                {
                    activeProcessId.Clear(); currentMap.Clear(); currentSnapshotUtc = observedUtc;
                    foreach (TcpProcessRecord i in tcps)
                    {
                        Port p = new Port(i.LocalAddress, i.LocalPort, TCPUDP.TCP);
                        map[p] = i.ProcessId;
                        currentMap[p] = i.ProcessId;
                        activeProcessId.Add(i.ProcessId);
                    }
                    foreach (UdpProcessRecord i in udps)
                    {
                        Port p = new Port(i.LocalAddress, i.LocalPort, TCPUDP.UDP);
                        map[p] = i.ProcessId;
                        currentMap[p] = i.ProcessId;
                        activeProcessId.Add(i.ProcessId);
                    }
                }

            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("TrafficWatch socket snapshot: {0}", ex.GetType().Name); }
            finally { System.Threading.Interlocked.Exchange(ref pendingSnapshot, 0); }
        }

        private HashSet<object> customers = new HashSet<object>();
        private readonly object timerLock = new object();
        private Timer timer;
        private Dictionary<Port, int> map;
        private readonly Dictionary<Port, int> currentMap;
        private DateTime currentSnapshotUtc;
        private readonly object mapLock = new object();
        private HashSet<int> activeProcessId;
    }

}
