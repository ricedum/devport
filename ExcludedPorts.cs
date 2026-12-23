using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace DevPort
{
    internal sealed class PortRange
    {
        internal int Start { get; private set; }
        internal int End { get; private set; }

        internal PortRange(int start, int end)
        {
            Start = start;
            End = end;
        }

        internal bool Contains(int port)
        {
            return port >= Start && port <= End;
        }
    }

    internal static class ExcludedPorts
    {
        private static readonly Regex Separator = new Regex(@"^\s*-{3,}\s+-{3,}\s*$");
        private static readonly Regex Heading = new Regex(@"^\s*\S+.*\s{2,}\S+");
        private static readonly Regex Legend = new Regex(@"^\s*\*\s*-");
        private static readonly Regex Range = new Regex(@"^\s*([0-9]{1,5})\s+([0-9]{1,5})\s*\*?\s*$");

        internal static List<PortRange> Read(bool ipv6)
        {
            string family = ipv6 ? "ipv6" : "ipv4";
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "netsh.exe"),
                Arguments = "interface " + family + " show excludedportrange protocol=tcp store=active",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process process = Process.Start(start))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var errors = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(5000))
                {
                    try
                    {
                        process.Kill();
                    }
                    catch (InvalidOperationException)
                    {
                    }
                    throw new TimeoutException("netsh timed out after 5 seconds.");
                }

                if (process.ExitCode != 0)
                {
                    string detail = FirstLine(errors.Result) ?? FirstLine(output.Result);
                    throw new InvalidOperationException(string.Format(
                        "netsh exited with code {0}.{1}", process.ExitCode, detail == null ? "" : " " + detail));
                }
                return Parse(output.Result);
            }
        }

        internal static List<PortRange> Parse(string output)
        {
            List<PortRange> ranges = new List<PortRange>();
            bool foundTable = false;
            string previousLine = "";
            using (StringReader reader = new StringReader(output))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (!foundTable)
                    {
                        foundTable = Separator.IsMatch(line) && Heading.IsMatch(previousLine);
                        previousLine = line;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(line) || Legend.IsMatch(line))
                    {
                        continue;
                    }

                    Match match = Range.Match(line);
                    if (!match.Success)
                    {
                        throw new InvalidOperationException("Unexpected row in the netsh exclusion table.");
                    }

                    int start = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                    int end = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                    if (start < 1 || end > 65535 || start > end)
                    {
                        throw new InvalidOperationException("Invalid range in the netsh exclusion table.");
                    }
                    ranges.Add(new PortRange(start, end));
                }
            }

            if (!foundTable)
            {
                throw new InvalidOperationException("The netsh exclusion table was missing.");
            }
            return ranges;
        }

        private static string FirstLine(string output)
        {
            using (StringReader reader = new StringReader(output))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        return line.Trim();
                    }
                }
            }
            return null;
        }
    }
}
