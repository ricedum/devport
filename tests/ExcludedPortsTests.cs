using System;
using System.Collections.Generic;

namespace DevPort
{
    internal static class ExcludedPortsTests
    {
        private const string Header = "\nStart Port    End Port\n----------    --------\n";

        private static int Main()
        {
            List<PortRange> ranges = ExcludedPorts.Parse(Header + "   3000    3099  *\n   65535    65535\n\n* - Administered port exclusions.\n");
            Check(ranges.Count == 2, "Both rows should be parsed.");
            Check(ranges[0].Contains(3000) && ranges[0].Contains(3099), "Endpoints should be inclusive.");
            Check(!ranges[0].Contains(2999) && !ranges[0].Contains(3100), "Adjacent ports should be excluded from the match.");
            Check(ranges[1].Contains(65535), "The highest port should be accepted.");
            Check(ExcludedPorts.Parse(Header + "\n* - Administered port exclusions.\n").Count == 0, "An empty table should be accepted.");
            Check(ExcludedPorts.Parse("\nPuerto inicial    Puerto final\n-------------    ------------\n 1    1\n")[0].Contains(1), "Localized headings should be accepted.");

            Reject("Access is denied.");
            Reject(Header + "Invalid output\n");
            Reject(Header + "4000 3999\n");
            Reject(Header + "0 100\n");
            Reject(Header + "65535 65536\n");

            Console.WriteLine("Exclusion parser tests passed.");
            return 0;
        }

        private static void Reject(string output)
        {
            try
            {
                ExcludedPorts.Parse(output);
            }
            catch (InvalidOperationException)
            {
                return;
            }
            throw new Exception("Invalid output was accepted: " + output);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
