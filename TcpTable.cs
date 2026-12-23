using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using System.Runtime.InteropServices;

namespace DevPort
{
    internal sealed class Listener
    {
        public IPAddress Address { get; private set; }
        public int ProcessId { get; private set; }

        internal Listener(IPAddress address, int processId)
        {
            Address = address;
            ProcessId = processId;
        }
    }

    internal static class TcpTable
    {
        private const uint AddressFamilyIPv4 = 2;
        private const uint AddressFamilyIPv6 = 23;
        private const int OwnerPidListener = 3;
        private const uint ErrorInsufficientBuffer = 122;

        [StructLayout(LayoutKind.Sequential)]
        private struct IPv4Row
        {
            public uint State;
            public uint LocalAddress;
            public uint LocalPort;
            public uint RemoteAddress;
            public uint RemotePort;
            public int ProcessId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IPv6Row
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
            public byte[] LocalAddress;
            public int LocalScopeId;
            public uint LocalPort;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
            public byte[] RemoteAddress;
            public uint RemoteScopeId;
            public uint RemotePort;
            public uint State;
            public int ProcessId;
        }

        [DllImport("iphlpapi.dll")]
        private static extern uint GetExtendedTcpTable(
            IntPtr table, ref int size, [MarshalAs(UnmanagedType.Bool)] bool sort,
            uint addressFamily, int tableClass, uint reserved);

        public static Listener[] ReadListeners(int port, bool ipv6)
        {
            uint family = ipv6 ? AddressFamilyIPv6 : AddressFamilyIPv4;
            int size = 4096;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                int capacity = size;
                IntPtr table = Marshal.AllocHGlobal(capacity);
                try
                {
                    uint result = GetExtendedTcpTable(table, ref size, true, family, OwnerPidListener, 0);
                    if (result == 0)
                    {
                        return ReadRows(table, capacity, port, ipv6);
                    }
                    if (result != ErrorInsufficientBuffer)
                    {
                        throw new Win32Exception((int)result);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(table);
                }
            }

            throw new Win32Exception((int)ErrorInsufficientBuffer);
        }

        private static Listener[] ReadRows(IntPtr table, int capacity, int port, bool ipv6)
        {
            int rowSize = ipv6 ? Marshal.SizeOf(typeof(IPv6Row)) : Marshal.SizeOf(typeof(IPv4Row));
            int count = Marshal.ReadInt32(table);
            if (count < 0 || count > (capacity - sizeof(uint)) / rowSize)
            {
                throw new InvalidOperationException("Windows returned an invalid TCP listener table size.");
            }

            List<Listener> matches = new List<Listener>();
            IntPtr current = IntPtr.Add(table, sizeof(uint));
            for (int index = 0; index < count; index++, current = IntPtr.Add(current, rowSize))
            {
                if (ipv6)
                {
                    IPv6Row row = (IPv6Row)Marshal.PtrToStructure(current, typeof(IPv6Row));
                    if (HostPort(row.LocalPort) == port)
                    {
                        long scopeId = unchecked((uint)IPAddress.NetworkToHostOrder(row.LocalScopeId));
                        matches.Add(new Listener(new IPAddress(row.LocalAddress, scopeId), row.ProcessId));
                    }
                }
                else
                {
                    IPv4Row row = (IPv4Row)Marshal.PtrToStructure(current, typeof(IPv4Row));
                    if (HostPort(row.LocalPort) == port)
                    {
                        matches.Add(new Listener(new IPAddress(BitConverter.GetBytes(row.LocalAddress)), row.ProcessId));
                    }
                }
            }

            return matches.ToArray();
        }

        private static int HostPort(uint port)
        {
            return unchecked((ushort)IPAddress.NetworkToHostOrder((short)port));
        }
    }
}
