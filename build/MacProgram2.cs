using System;
using BokuShared;

namespace Boku
{
    static partial class Program2
    {
        public static Version ThisVersion = new Version(1, 6, 18, 0);
        public static string UpdateCode = "";
        public static string CurrentKCodeVersion = "10";
        public static CmdLine CmdLine;
        public static SiteOptions SiteOptions;
        public static string MicrobitCmdLine = null;
        public static bool bShowVersionWarning = false;
        public static bool InstallerOptCheckForUpdates = false;
        public static bool InstallerOptSendInstrumentation = false;
    }
}
