using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace DevPort
{
    internal static class Program
    {
        private const string Usage = "Usage: devport <port>  |  --help  |  --version";

        private static int Main(string[] args)
        {
            if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h" || args[0] == "/?"))
            {
                Console.WriteLine("Diagnose a Windows TCP port conflict.");
                Console.WriteLine(Usage);
                return 0;
            }

            if (args.Length == 1 && args[0] == "--version")
            {
                Console.WriteLine("devport 0.1.0");
                return 0;
            }

            int port;
            if (args.Length != 1 ||
                !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out port) ||
                port < 1 || port > 65535)
            {
                Console.Error.WriteLine("Enter one TCP port from 1 to 65535.");
                Console.Error.WriteLine(Usage);
                return 2;
            }

            return Diagnose(port);
        }

        private static int Diagnose(int port)
        {
            List<string> findings = new List<string>();
            List<string> errors = new List<string>();
            Dictionary<int, string> owners = new Dictionary<int, string>();
            bool hasListener = false;
            bool hasExclusion = false;

            foreach (bool ipv6 in new[] { false, true })
            {
                string family = ipv6 ? "IPv6" : "IPv4";
                try
                {
                    foreach (Listener listener in TcpTable.ReadListeners(port, ipv6))
                    {
                        string address = ipv6 ? "[" + listener.Address + "]" : listener.Address.ToString();
                        string owner;
                        if (!owners.TryGetValue(listener.ProcessId, out owner))
                        {
                            owner = DescribeOwner(listener.ProcessId);
                            owners.Add(listener.ProcessId, owner);
                        }
                        findings.Add(string.Format("  Listening   {0}:{1} ({2})", address, port, owner));
                        hasListener = true;
                    }
                }
                catch (Exception error)
                {
                    if (!(error is Win32Exception) && !(error is InvalidOperationException))
                    {
                        throw;
                    }
                    errors.Add(family + " listener check failed. " + error.Message);
                }

                try
                {
                    foreach (PortRange range in ExcludedPorts.Read(ipv6))
                    {
                        if (range.Contains(port))
                        {
                            findings.Add(string.Format("  Excluded    {0} TCP range {1}-{2}", family, range.Start, range.End));
                            hasExclusion = true;
                        }
                    }
                }
                catch (Exception error)
                {
                    if (!(error is Win32Exception) && !(error is InvalidOperationException) && !(error is TimeoutException))
                    {
                        throw;
                    }
                    errors.Add(family + " exclusion check failed. " + error.Message);
                }
            }

            string status;
            string next;
            int exitCode;
            if (hasExclusion)
            {
                status = "CONFLICT FOUND";
                next = "Configure your app to use a port outside the excluded range.";
                exitCode = 1;
            }
            else if (hasListener)
            {
                status = "CONFLICT FOUND";
                next = "If you own the listening app, stop it normally or configure your app to use another port.";
                exitCode = 1;
            }
            else if (errors.Count > 0)
            {
                status = "CHECK INCOMPLETE";
                next = "Review the failed checks and confirm the bind address in your app settings.";
                exitCode = 2;
            }
            else
            {
                status = "NO CONFLICT FOUND";
                next = "Retry your app and check its exact bind address and error if it still fails.";
                exitCode = 0;
            }

            Console.WriteLine("TCP {0} | {1}", port, status);
            foreach (string finding in findings)
            {
                Console.WriteLine(finding);
            }
            foreach (string error in errors)
            {
                Console.WriteLine("  Unchecked   " + error);
            }
            Console.WriteLine("  Next        " + next);
            return exitCode;
        }

        private static string DescribeOwner(int processId)
        {
            string pid = "PID " + processId;
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return process.ProcessName + ", " + pid;
                }
            }
            catch (Exception error)
            {
                if (!(error is ArgumentException) && !(error is Win32Exception) && !(error is InvalidOperationException))
                {
                    throw;
                }
                return pid;
            }
        }
    }
}
