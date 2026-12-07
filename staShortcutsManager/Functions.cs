using System.Runtime.InteropServices.ComTypes;
using staShortcutsManager.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace staShortcutsManager
{
    internal class Functions
    {
        private static string DesktopPath => Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        private static string staPath;
        private static string sddPath;

        public static bool staCheck()
        {
            string[] possiblePaths = { @"C:\sta\sta.exe", @"C:\ProgramData\sta\sta.exe" };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool sddCheck()
        {
            string[] possiblePaths = { @"C:\sta\sdd.exe", @"C:\ProgramData\sta\sdd.exe" };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    return true;
                }
            }
            return false;
        }

        public static string staLocation()
        {
            string[] possiblePaths = { @"C:\sta\sta.exe", @"C:\ProgramData\sta\sta.exe" };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    staPath = path;
                    return path;
                }
            }
            return "nf";
        }

        public static string sddLocation()
        {
            string[] possiblePaths = { @"C:\sta\sdd.exe", @"C:\ProgramData\sta\sdd.exe" };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    sddPath = path;
                    return path;
                }
            }
            return "nf";
        }

        public static bool CreateShortcut(string bootPath, string shortcutName, bool customIcon, string iconLocation)
        {
            if (string.IsNullOrWhiteSpace(shortcutName) || shortcutName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                using (MessageForm mf = new MessageForm("Shortcut name is empty or contains invalid characters (\\ / : * ? \" < > |).", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog();
                }
                return false;
            }

            string shortcutFile = $"{shortcutName}.lnk";
            string targetPath = (Settings.Default.useSdd) ? sddLocation() : staLocation();
            string shortcutPath = Path.Combine(DesktopPath, shortcutFile);

            if (targetPath == "nf" || targetPath == null)
            {
                using (MessageForm mf = new MessageForm($"An error has occurred while creating shortcut:\n{((Settings.Default.useSdd) ? "sdd" : "sta")} not detected. Please reinstall it and try again.", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog();
                }
                return false;
            }

            IShellLinkW link = null;
            try
            {
                link = (IShellLinkW)new ShellLink();
                link.SetPath(targetPath);
                link.SetArguments($"-f -p \"{bootPath}\"");
                link.SetWorkingDirectory(Path.GetDirectoryName(targetPath));
                link.SetDescription($"StA shortcut for switching to {shortcutName}.");
                if (customIcon)
                    link.SetIconLocation(iconLocation, 0);

                ((IPersistFile)link).Save(shortcutPath, true);

                using (MessageForm mf = new MessageForm($"{shortcutName} shortcut created successfully.", "sta Shortcuts Manager", "Default"))
                {
                    mf.ShowDialog();
                }
                return true;
            }
            catch (Exception ex)
            {
                using (MessageForm mf = new MessageForm($"An error has occurred while creating shortcut:\n{ex.Message}", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog();
                }
                return false;
            }
            finally
            {
                if (link != null)
                    Marshal.FinalReleaseComObject(link);
            }
        }

        public static bool InternetAvailability()
        {
            try
            {
                var request = WebRequest.Create("http://clients3.google.com/generate_204");
                request.Timeout = 6000;
                using (var response = request.GetResponse()) { return true; }
            }
            catch { return false; }
        }

        public static bool staUpdate()
        {
            string staUrl = "https://github.com/Alexey-Proger/files/releases/download/SSM/sta.exe";
            staPath = @"C:\sta\sta.exe";
            string folderPath = @"C:\sta\";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
            try
            {
                using (WebClient client = new WebClient())
                {
                    client.DownloadFile(staUrl, staPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                using (MessageForm mf = new MessageForm($"An error has occurred while downloading sta:\n{ex}", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog();
                }
                return false;
            }
        }

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        [ClassInterface(ClassInterfaceType.None)]
        private class ShellLink { }

        [ComImport]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath(IntPtr file, int maxPath, IntPtr findData, uint flags);
            void GetIDList(out IntPtr pidl);
            void SetIDList(IntPtr pidl);
            void GetDescription(IntPtr name, int maxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory(IntPtr dir, int maxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments(IntPtr args, int maxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short hotkey);
            void SetHotkey(short hotkey);
            void GetShowCmd(out int showCmd);
            void SetShowCmd(int showCmd);
            void GetIconLocation(IntPtr iconPath, int maxPath, out int iconIndex);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int iconIndex);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pathRel, uint reserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }
    }
}
