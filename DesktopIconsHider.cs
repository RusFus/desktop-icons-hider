using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Desktop Icons Hider")]
[assembly: System.Reflection.AssemblyDescription("Hides unselected desktop icons and restores their positions")]
[assembly: System.Reflection.AssemblyProduct("Desktop Icons Hider")]
[assembly: System.Reflection.AssemblyCompany("Desktop Icons Hider contributors")]
[assembly: System.Reflection.AssemblyCopyright("Copyright © 2026 Desktop Icons Hider contributors")]
[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.1.0")]

namespace DesktopIconsHider
{
    internal static class NativeMethods
    {
        public const uint WM_HOTKEY = 0x0312;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;

        public const uint SMTO_BLOCK = 0x0001;
        public const uint SMTO_ABORTIFHUNG = 0x0002;

        public const int LVM_FIRST = 0x1000;
        public const int LVM_GETITEMCOUNT = LVM_FIRST + 4;
        public const int LVM_SETITEMPOSITION = LVM_FIRST + 15;
        public const int LVM_GETITEMPOSITION = LVM_FIRST + 16;
        public const int LVM_GETITEMTEXTW = LVM_FIRST + 115;

        public const int GWL_STYLE = -16;
        public const int LVS_AUTOARRANGE = 0x0100;

        public const uint GW_CHILD = 5;
        public const uint GW_HWNDNEXT = 2;

        public const uint PROCESS_VM_OPERATION = 0x0008;
        public const uint PROCESS_VM_READ = 0x0010;
        public const uint PROCESS_VM_WRITE = 0x0020;
        public const uint PROCESS_QUERY_INFORMATION = 0x0400;

        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_RESERVE = 0x2000;
        public const uint MEM_RELEASE = 0x8000;
        public const uint PAGE_READWRITE = 0x04;

        public const uint SHCNE_UPDATEITEM = 0x00002000;
        public const uint SHCNE_UPDATEDIR = 0x00001000;
        public const uint SHCNF_PATHW = 0x0005;

        public const uint SHGFI_DISPLAYNAME = 0x00000200;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LVITEM
        {
            public uint mask;
            public int iItem;
            public int iSubItem;
            public uint state;
            public uint stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public IntPtr lParam;
            public int iIndent;
            public int iGroupId;
            public uint cColumns;
            public IntPtr puColumns;
            public IntPtr piColFmt;
            public int iGroup;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
        public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr VirtualAllocEx(
            IntPtr hProcess, IntPtr lpAddress, IntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, IntPtr dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WriteProcessMemory(
            IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ReadProcessMemory(
            IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern void SHChangeNotify(uint wEventId, uint uFlags, string dwItem1, string dwItem2);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(
            string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        public static string GetClassName(IntPtr hWnd)
        {
            StringBuilder builder = new StringBuilder(256);
            GetClassNameW(hWnd, builder, builder.Capacity);
            return builder.ToString();
        }
    }

    /// <summary>
    /// Строки интерфейса на русском и английском языках. Язык берётся из
    /// аргумента --lang, сохранённой настройки или языка системы.
    /// </summary>
    internal static class Loc
    {
        private static bool english;
        private static bool initialized;

        public static bool English
        {
            get
            {
                EnsureInitialized();
                return english;
            }
        }

        public static void Initialize(string[] args)
        {
            bool? requested = LanguageFromArgs(args);
            if (!requested.HasValue)
                requested = LanguageFromSettings();
            if (!requested.HasValue)
                requested = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ru";

            english = requested.Value;
            initialized = true;
        }

        public static void SetEnglish(bool value)
        {
            english = value;
            initialized = true;
            SaveLanguage(value);
        }

        public static string T(string russian, string englishText)
        {
            EnsureInitialized();
            return english ? englishText : russian;
        }

        private static void EnsureInitialized()
        {
            if (!initialized)
                Initialize(null);
        }

        private static bool? LanguageFromArgs(string[] args)
        {
            if (args == null)
                return null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? string.Empty;
                string value = null;
                if (arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                    value = arg.Substring("--lang=".Length);
                else if (arg.Equals("--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    value = args[++i];

                if (value == null)
                    continue;

                value = value.Trim().ToLowerInvariant();
                if (value == "en" || value == "english")
                    return true;
                if (value == "ru" || value == "russian")
                    return false;
            }

            return null;
        }

        private static bool? LanguageFromSettings()
        {
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path))
                    return null;

                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                        continue;

                    string key = line.Substring(0, separator).Trim();
                    if (!key.Equals("lang", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string value = line.Substring(separator + 1).Trim().ToLowerInvariant();
                    if (value == "en" || value == "english")
                        return true;
                    if (value == "ru" || value == "russian")
                        return false;
                }
            }
            catch
            {
            }

            return null;
        }

        private static void SaveLanguage(bool value)
        {
            try
            {
                Directory.CreateDirectory(HiderService.RootDir);
                File.WriteAllText(
                    SettingsPath,
                    "lang=" + (value ? "en" : "ru") + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static string SettingsPath
        {
            get { return Path.Combine(HiderService.RootDir, "settings.ini"); }
        }
    }

    /// <summary>
    /// Поиск окна со значками рабочего стола. GetWindow используется намеренно:
    /// на части систем FindWindow/FindWindowEx не находят вложенные окна оболочки.
    /// </summary>
    internal static class DesktopIcons
    {
        private const string AdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

        public static IntPtr FindDefView()
        {
            IntPtr progman = NativeMethods.FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
            {
                IntPtr view = FindChildByClass(progman, "SHELLDLL_DefView", 3);
                if (view != IntPtr.Zero)
                    return view;
            }

            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                string className = NativeMethods.GetClassName(hwnd);
                if (className == "Progman" || className == "WorkerW")
                {
                    IntPtr view = FindChildByClass(hwnd, "SHELLDLL_DefView", 3);
                    if (view != IntPtr.Zero)
                    {
                        found = view;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        public static IntPtr FindListView()
        {
            IntPtr view = FindDefView();
            if (view == IntPtr.Zero)
                return IntPtr.Zero;
            return FindChildByClass(view, "SysListView32", 2);
        }

        public static bool IsGloballyHidden()
        {
            IntPtr listView = FindListView();
            if (listView != IntPtr.Zero && !NativeMethods.IsWindowVisible(listView))
                return true;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AdvancedKey, false))
                {
                    if (key == null)
                        return false;
                    object value = key.GetValue("HideIcons");
                    return value != null && Convert.ToInt32(value) != 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static IntPtr FindChildByClass(IntPtr parent, string className, int maxDepth)
        {
            for (IntPtr child = NativeMethods.GetWindow(parent, NativeMethods.GW_CHILD);
                 child != IntPtr.Zero;
                 child = NativeMethods.GetWindow(child, NativeMethods.GW_HWNDNEXT))
            {
                string childClass = NativeMethods.GetClassName(child);
                if (childClass == className)
                    return child;

                if (maxDepth > 1)
                {
                    IntPtr deeper = FindChildByClass(child, className, maxDepth - 1);
                    if (deeper != IntPtr.Zero)
                        return deeper;
                }
            }

            return IntPtr.Zero;
        }
    }

    internal sealed class IconInfo
    {
        public int Index;
        public string Name;
        public int X;
        public int Y;
    }

    internal sealed class IconPosition
    {
        public string Name;
        public int X;
        public int Y;
    }

    /// <summary>
    /// Чтение и установка позиций значков в списке рабочего стола (SysListView32).
    /// </summary>
    internal static class DesktopView
    {
        private const int TextChars = 512;

        public static bool TryRead(out List<IconInfo> icons)
        {
            icons = null;

            IntPtr listView = DesktopIcons.FindListView();
            if (listView == IntPtr.Zero)
                return false;

            uint processId;
            NativeMethods.GetWindowThreadProcessId(listView, out processId);
            if (processId == 0)
                return false;

            IntPtr process = NativeMethods.OpenProcess(
                NativeMethods.PROCESS_VM_OPERATION | NativeMethods.PROCESS_VM_READ |
                NativeMethods.PROCESS_VM_WRITE | NativeMethods.PROCESS_QUERY_INFORMATION,
                false,
                processId);
            if (process == IntPtr.Zero)
                return false;

            int count = (int)Send(listView, NativeMethods.LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero).ToInt64();
            if (count < 0)
                count = 0;

            int structSize = Marshal.SizeOf(typeof(NativeMethods.LVITEM));
            int pointSize = Marshal.SizeOf(typeof(NativeMethods.POINT));
            int textBytes = TextChars * 2;
            int remoteSize = structSize + textBytes + pointSize + 32;

            IntPtr remote = NativeMethods.VirtualAllocEx(
                process, IntPtr.Zero, new IntPtr(remoteSize),
                NativeMethods.MEM_COMMIT | NativeMethods.MEM_RESERVE, NativeMethods.PAGE_READWRITE);
            if (remote == IntPtr.Zero)
            {
                NativeMethods.CloseHandle(process);
                return false;
            }

            IntPtr remoteItem = remote;
            IntPtr remoteText = new IntPtr(remote.ToInt64() + structSize);
            IntPtr remotePoint = new IntPtr(remote.ToInt64() + structSize + textBytes);
            IntPtr localItem = Marshal.AllocHGlobal(structSize);
            IntPtr localPoint = Marshal.AllocHGlobal(pointSize);
            byte[] itemBytes = new byte[structSize];
            byte[] pointBytes = new byte[pointSize];
            byte[] textBuffer = new byte[textBytes];

            List<IconInfo> result = new List<IconInfo>();

            try
            {
                for (int i = 0; i < count; i++)
                {
                    NativeMethods.LVITEM item = new NativeMethods.LVITEM();
                    item.iSubItem = 0;
                    item.pszText = remoteText;
                    item.cchTextMax = TextChars;

                    Marshal.StructureToPtr(item, localItem, false);
                    Marshal.Copy(localItem, itemBytes, 0, structSize);

                    IntPtr written;
                    if (!NativeMethods.WriteProcessMemory(
                            process, remoteItem, itemBytes, new IntPtr(structSize), out written))
                        break;

                    Send(listView, NativeMethods.LVM_GETITEMTEXTW, new IntPtr(i), remoteItem);

                    IntPtr read;
                    byte[] nameBuffer = new byte[textBytes];
                    if (!NativeMethods.ReadProcessMemory(
                            process, remoteText, nameBuffer, new IntPtr(textBytes), out read))
                        break;

                    int terminator = -1;
                    for (int k = 0; k + 1 < nameBuffer.Length; k += 2)
                    {
                        if (nameBuffer[k] == 0 && nameBuffer[k + 1] == 0)
                        {
                            terminator = k;
                            break;
                        }
                    }

                    string name = Encoding.Unicode.GetString(
                        nameBuffer, 0, terminator >= 0 ? terminator : nameBuffer.Length);

                    NativeMethods.POINT point = new NativeMethods.POINT();
                    Marshal.StructureToPtr(point, localPoint, false);
                    Marshal.Copy(localPoint, pointBytes, 0, pointSize);

                    if (!NativeMethods.WriteProcessMemory(
                            process, remotePoint, pointBytes, new IntPtr(pointSize), out written))
                        break;

                    Send(listView, NativeMethods.LVM_GETITEMPOSITION, new IntPtr(i), remotePoint);

                    byte[] positionBuffer = new byte[pointSize];
                    if (!NativeMethods.ReadProcessMemory(
                            process, remotePoint, positionBuffer, new IntPtr(pointSize), out read))
                        break;

                    IconInfo info = new IconInfo();
                    info.Index = i;
                    info.Name = name;
                    info.X = BitConverter.ToInt32(positionBuffer, 0);
                    info.Y = BitConverter.ToInt32(positionBuffer, 4);
                    result.Add(info);
                }

                icons = result;
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(localItem);
                Marshal.FreeHGlobal(localPoint);
                NativeMethods.VirtualFreeEx(process, remote, IntPtr.Zero, NativeMethods.MEM_RELEASE);
                NativeMethods.CloseHandle(process);
            }
        }

        public static bool IsAutoArrange()
        {
            IntPtr listView = DesktopIcons.FindListView();
            if (listView == IntPtr.Zero)
                return false;

            long style = NativeMethods.GetWindowLongPtr(listView, NativeMethods.GWL_STYLE).ToInt64();
            return (style & NativeMethods.LVS_AUTOARRANGE) != 0;
        }

        public static int ApplyPositions(IList<IconPosition> positions)
        {
            if (positions == null || positions.Count == 0)
                return 0;

            List<IconInfo> icons;
            if (!TryRead(out icons) || icons == null)
                return 0;

            Dictionary<string, int> indexByName =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (IconInfo icon in icons)
            {
                if (!string.IsNullOrEmpty(icon.Name) && !indexByName.ContainsKey(icon.Name))
                    indexByName[icon.Name] = icon.Index;
            }

            IntPtr listView = DesktopIcons.FindListView();
            if (listView == IntPtr.Zero)
                return 0;

            int applied = 0;
            foreach (IconPosition position in positions)
            {
                if (string.IsNullOrEmpty(position.Name))
                    continue;

                int index;
                if (!indexByName.TryGetValue(position.Name, out index))
                    continue;

                uint x = (uint)(position.X & 0xFFFF);
                uint y = (uint)(position.Y & 0xFFFF);
                long packed = ((long)y << 16) | (long)x;
                Send(listView, NativeMethods.LVM_SETITEMPOSITION, new IntPtr(index), new IntPtr(packed));
                applied++;
            }

            return applied;
        }

        public static bool WaitForNames(IList<string> names, bool present, int timeoutMs)
        {
            if (names == null || names.Count == 0)
                return true;

            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                List<IconInfo> icons;
                if (TryRead(out icons) && icons != null)
                {
                    HashSet<string> current = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (IconInfo icon in icons)
                    {
                        if (!string.IsNullOrEmpty(icon.Name))
                            current.Add(icon.Name);
                    }

                    bool allMatch = true;
                    foreach (string name in names)
                    {
                        if (current.Contains(name) != present)
                        {
                            allMatch = false;
                            break;
                        }
                    }

                    if (allMatch)
                        return true;
                }

                if (DateTime.UtcNow >= deadline)
                    return false;

                Thread.Sleep(150);
            }
        }

        public static void NotifyItem(string path)
        {
            try
            {
                NativeMethods.SHChangeNotify(
                    NativeMethods.SHCNE_UPDATEITEM, NativeMethods.SHCNF_PATHW, path, null);
            }
            catch
            {
            }
        }

        public static void NotifyDirectory(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                NativeMethods.SHChangeNotify(
                    NativeMethods.SHCNE_UPDATEDIR, NativeMethods.SHCNF_PATHW, path, null);
            }
            catch
            {
            }
        }

        private static IntPtr Send(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam)
        {
            IntPtr result;
            NativeMethods.SendMessageTimeout(
                hWnd, msg, wParam, lParam,
                NativeMethods.SMTO_BLOCK | NativeMethods.SMTO_ABORTIFHUNG,
                3000,
                out result);
            return result;
        }
    }

    internal sealed class DesktopItem
    {
        public string FullPath;
        public string DisplayName;
        public string Label;
        public bool IsPublic;
        public bool IsDirectory;
        public bool IsHidden;
    }

    /// <summary>
    /// Список файлов, папок и ярлыков, которые сейчас показаны на рабочем столе.
    /// Системные значки (Корзина, Этот компьютер) сюда не входят.
    /// </summary>
    internal static class DesktopEnumerator
    {
        public static List<DesktopItem> GetItems()
        {
            HashSet<string> visibleNames = null;
            List<IconInfo> icons;
            if (DesktopView.TryRead(out icons) && icons != null)
            {
                visibleNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (IconInfo icon in icons)
                {
                    if (!string.IsNullOrEmpty(icon.Name))
                        visibleNames.Add(icon.Name);
                }
            }

            List<DesktopItem> result = new List<DesktopItem>();

            AddFolder(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                false, visibleNames, result);
            AddFolder(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                true, visibleNames, result);

            result.Sort(delegate(DesktopItem a, DesktopItem b)
            {
                return StringComparer.CurrentCultureIgnoreCase.Compare(a.DisplayName, b.DisplayName);
            });

            AssignLabels(result);
            return result;
        }

        public static void AssignLabels(IList<DesktopItem> items)
        {
            Dictionary<string, int> nameCounts =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DesktopItem item in items)
            {
                int count;
                nameCounts.TryGetValue(item.DisplayName, out count);
                nameCounts[item.DisplayName] = count + 1;
            }

            foreach (DesktopItem item in items)
            {
                item.Label = item.DisplayName;
                if (nameCounts[item.DisplayName] > 1)
                    item.Label = item.DisplayName + (item.IsPublic
                        ? Loc.T(" (общие)", " (shared)")
                        : Loc.T(" (личные)", " (personal)"));
            }
        }

        private static void AddFolder(
            string folder, bool isPublic, HashSet<string> visibleNames, List<DesktopItem> result)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;

            string[] entries;
            try
            {
                entries = Directory.GetFileSystemEntries(folder);
            }
            catch
            {
                return;
            }

            foreach (string path in entries)
            {
                string fileName = Path.GetFileName(path);
                if (fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
                    continue;

                string displayName = GetDisplayName(path, fileName);
                if (visibleNames != null && !visibleNames.Contains(displayName))
                    continue;

                DesktopItem item = new DesktopItem();
                item.FullPath = path;
                item.DisplayName = displayName;
                item.Label = displayName;
                item.IsPublic = isPublic;
                item.IsDirectory = Directory.Exists(path);
                result.Add(item);
            }
        }

        private static string GetDisplayName(string path, string fallback)
        {
            try
            {
                NativeMethods.SHFILEINFO info = new NativeMethods.SHFILEINFO();
                IntPtr result = NativeMethods.SHGetFileInfo(
                    path,
                    0,
                    ref info,
                    (uint)Marshal.SizeOf(typeof(NativeMethods.SHFILEINFO)),
                    NativeMethods.SHGFI_DISPLAYNAME);

                if (result != IntPtr.Zero && !string.IsNullOrEmpty(info.szDisplayName))
                    return info.szDisplayName;
            }
            catch
            {
            }

            return fallback;
        }
    }

    internal sealed class HideResult
    {
        public int Moved;
        public int AttributeHidden;
        public bool PositionsSaved;
        public bool AutoArrange;
        public List<string> Failed = new List<string>();

        public int HiddenTotal
        {
            get { return Moved + AttributeHidden; }
        }
    }

    internal sealed class RestoreResult
    {
        public bool WasActive;
        public int FilesBack;
        public int AttributesRestored;
        public int PositionsTotal;
        public int PositionsApplied;
        public bool AutoArrange;
        public bool StateKept;
        public List<string> Failed = new List<string>();
    }

    internal sealed class UpdateResult
    {
        public int Moved;
        public int AttributeHidden;
        public int RestoredFiles;
        public int RestoredAttributes;
        public int PositionsApplied;
        public int RemainingHidden;
        public List<string> Failed = new List<string>();

        public int HiddenTotal
        {
            get { return Moved + AttributeHidden; }
        }

        public int RestoredTotal
        {
            get { return RestoredFiles + RestoredAttributes; }
        }
    }

    /// <summary>
    /// Прячет выбранные значки в служебную папку, сохраняет их координаты,
    /// а затем возвращает файлы и расположение.
    /// </summary>
    internal static class HiderService
    {
        private sealed class MoveRecord
        {
            public string Source;
            public string Target;
            public string DisplayName;
        }

        private sealed class AttrRecord
        {
            public string Path;
            public int Attributes;
            public string DisplayName;
        }

        private sealed class PosRecord
        {
            public string Name;
            public int X;
            public int Y;
        }

        private sealed class StateData
        {
            public bool AutoArrange;
            public string SessionDir;
            public List<MoveRecord> Moves = new List<MoveRecord>();
            public List<AttrRecord> Attrs = new List<AttrRecord>();
            public List<PosRecord> Positions = new List<PosRecord>();
        }

        public static string RootDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DesktopIconsHider");
            }
        }

        public static string StatePath
        {
            get { return Path.Combine(RootDir, "state.dat"); }
        }

        public static bool IsActive
        {
            get { return File.Exists(StatePath); }
        }

        /// <summary>
        /// Элементы, которые сейчас скрыты в рамках активной сессии.
        /// Нужны, чтобы показывать их в общем списке без галочек.
        /// </summary>
        public static List<DesktopItem> GetHiddenItems()
        {
            List<DesktopItem> result = new List<DesktopItem>();
            StateData state = LoadState();
            if (state == null)
                return result;

            string common = Environment.GetFolderPath(
                Environment.SpecialFolder.CommonDesktopDirectory);

            foreach (MoveRecord move in state.Moves)
            {
                DesktopItem item = new DesktopItem();
                item.FullPath = move.Source;
                item.DisplayName = string.IsNullOrEmpty(move.DisplayName)
                    ? FallbackDisplayName(move.Source)
                    : move.DisplayName;
                item.Label = item.DisplayName;
                item.IsHidden = true;
                item.IsDirectory = Directory.Exists(move.Target);
                item.IsPublic = IsUnder(move.Source, common);
                result.Add(item);
            }

            foreach (AttrRecord attr in state.Attrs)
            {
                DesktopItem item = new DesktopItem();
                item.FullPath = attr.Path;
                item.DisplayName = string.IsNullOrEmpty(attr.DisplayName)
                    ? FallbackDisplayName(attr.Path)
                    : attr.DisplayName;
                item.Label = item.DisplayName;
                item.IsHidden = true;
                item.IsDirectory = Directory.Exists(attr.Path);
                item.IsPublic = IsUnder(attr.Path, common);
                result.Add(item);
            }

            return result;
        }

        private static string FallbackDisplayName(string path)
        {
            string fileName = Path.GetFileName(path);
            if (fileName.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                return Path.GetFileNameWithoutExtension(path);
            return fileName;
        }

        private static bool IsUnder(string path, string folder)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(folder))
                return false;

            string prefix = folder.TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        public static HideResult Hide(IList<DesktopItem> items)
        {
            if (items == null)
                throw new ArgumentNullException("items");
            if (IsActive)
                throw new InvalidOperationException(
                    Loc.T("Предыдущие значки ещё не возвращены.", "Previous icons have not been restored yet."));

            HideResult result = new HideResult();
            result.AutoArrange = DesktopView.IsAutoArrange();

            Directory.CreateDirectory(RootDir);
            string sessionDir = Path.Combine(
                RootDir, "hidden-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(sessionDir);

            StateData state = new StateData();
            state.AutoArrange = result.AutoArrange;
            state.SessionDir = sessionDir;

            List<IconInfo> positions;
            if (DesktopView.TryRead(out positions) && positions != null)
            {
                result.PositionsSaved = true;
                foreach (IconInfo icon in positions)
                {
                    if (string.IsNullOrEmpty(icon.Name))
                        continue;

                    PosRecord record = new PosRecord();
                    record.Name = icon.Name;
                    record.X = icon.X;
                    record.Y = icon.Y;
                    state.Positions.Add(record);
                }
            }

            SaveState(state);

            List<string> hiddenNames = new List<string>();
            int counter = 0;

            foreach (DesktopItem item in items)
            {
                if (!File.Exists(item.FullPath) && !Directory.Exists(item.FullPath))
                    continue;

                counter++;
                string target = Path.Combine(
                    sessionDir,
                    counter.ToString("D3") + "_" + SafeFileName(Path.GetFileName(item.FullPath)));

                MoveRecord move = new MoveRecord();
                move.Source = item.FullPath;
                move.Target = target;
                move.DisplayName = item.DisplayName;
                state.Moves.Add(move);
                SaveState(state);

                if (TryMove(item.FullPath, target))
                {
                    result.Moved++;
                    hiddenNames.Add(item.DisplayName);
                    DesktopView.NotifyItem(item.FullPath);
                    continue;
                }

                state.Moves.Remove(move);

                try
                {
                    FileAttributes original = File.GetAttributes(item.FullPath);
                    File.SetAttributes(
                        item.FullPath, original | FileAttributes.Hidden | FileAttributes.System);

                    AttrRecord attr = new AttrRecord();
                    attr.Path = item.FullPath;
                    attr.Attributes = (int)original;
                    attr.DisplayName = item.DisplayName;
                    state.Attrs.Add(attr);
                    SaveState(state);

                    result.AttributeHidden++;
                    hiddenNames.Add(item.DisplayName);
                    DesktopView.NotifyItem(item.FullPath);
                }
                catch
                {
                    SaveState(state);
                    result.Failed.Add(item.Label);
                }
            }

            DesktopView.NotifyDirectory(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            DesktopView.NotifyDirectory(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

            if (hiddenNames.Count > 0)
                DesktopView.WaitForNames(hiddenNames, false, 8000);

            if (result.HiddenTotal == 0)
                DeleteState(state);

            return result;
        }

        /// <summary>
        /// Меняет набор скрытых значков внутри уже открытой сессии:
        /// возвращает отмеченные скрытые элементы и убирает снятые с учёта.
        /// </summary>
        public static UpdateResult ApplyChanges(
            IList<DesktopItem> toHide, IList<string> restorePaths)
        {
            UpdateResult result = new UpdateResult();

            StateData state = LoadState();
            if (state == null)
            {
                if (toHide == null || toHide.Count == 0)
                    return result;

                HideResult hidden = Hide(toHide);
                result.Moved = hidden.Moved;
                result.AttributeHidden = hidden.AttributeHidden;
                result.Failed.AddRange(hidden.Failed);
                result.RemainingHidden = hidden.HiddenTotal;
                return result;
            }

            HashSet<string> restore =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (restorePaths != null)
            {
                foreach (string path in restorePaths)
                {
                    if (!string.IsNullOrEmpty(path))
                        restore.Add(path);
                }
            }

            List<string> restoredNames = new List<string>();
            List<MoveRecord> denied = new List<MoveRecord>();

            if (restore.Count > 0)
            {
                List<MoveRecord> moves = new List<MoveRecord>(state.Moves);
                foreach (MoveRecord move in moves)
                {
                    if (!restore.Contains(move.Source))
                        continue;

                    string fileName = string.IsNullOrEmpty(move.DisplayName)
                        ? FallbackDisplayName(move.Source)
                        : move.DisplayName;

                    bool targetExists =
                        File.Exists(move.Target) || Directory.Exists(move.Target);
                    if (!targetExists)
                    {
                        state.Moves.Remove(move);
                        SaveState(state);
                        continue;
                    }

                    if (File.Exists(move.Source) || Directory.Exists(move.Source))
                    {
                        result.Failed.Add(fileName);
                        continue;
                    }

                    bool moved = false;
                    try
                    {
                        string parent = Path.GetDirectoryName(move.Source);
                        if (!string.IsNullOrEmpty(parent))
                            Directory.CreateDirectory(parent);

                        if (Directory.Exists(move.Target))
                            Directory.Move(move.Target, move.Source);
                        else
                            File.Move(move.Target, move.Source);

                        moved = true;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Общие ярлыки вернём одним запуском с правами администратора.
                        denied.Add(move);
                        continue;
                    }
                    catch
                    {
                    }

                    if (moved)
                    {
                        result.RestoredFiles++;
                        restoredNames.Add(fileName);
                        state.Moves.Remove(move);
                        SaveState(state);
                        DesktopView.NotifyItem(move.Source);
                    }
                    else
                    {
                        result.Failed.Add(fileName);
                    }
                }

                if (denied.Count > 0)
                {
                    TryElevatedRestore(denied);

                    foreach (MoveRecord move in denied)
                    {
                        string fileName = string.IsNullOrEmpty(move.DisplayName)
                            ? FallbackDisplayName(move.Source)
                            : move.DisplayName;

                        if (File.Exists(move.Target) || Directory.Exists(move.Target))
                        {
                            result.Failed.Add(fileName);
                        }
                        else
                        {
                            result.RestoredFiles++;
                            restoredNames.Add(fileName);
                            state.Moves.Remove(move);
                            SaveState(state);
                            DesktopView.NotifyItem(move.Source);
                        }
                    }
                }

                List<AttrRecord> attrs = new List<AttrRecord>(state.Attrs);
                foreach (AttrRecord attr in attrs)
                {
                    if (!restore.Contains(attr.Path))
                        continue;

                    string fileName = string.IsNullOrEmpty(attr.DisplayName)
                        ? FallbackDisplayName(attr.Path)
                        : attr.DisplayName;

                    try
                    {
                        if (File.Exists(attr.Path) || Directory.Exists(attr.Path))
                            File.SetAttributes(
                                attr.Path, (FileAttributes)attr.Attributes);

                        result.RestoredAttributes++;
                        restoredNames.Add(fileName);
                        state.Attrs.Remove(attr);
                        SaveState(state);
                        DesktopView.NotifyItem(attr.Path);
                    }
                    catch
                    {
                        result.Failed.Add(fileName);
                    }
                }
            }

            DesktopView.NotifyDirectory(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            DesktopView.NotifyDirectory(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

            if (restoredNames.Count > 0)
                DesktopView.WaitForNames(restoredNames, true, 6000);

            List<string> hiddenNames = new List<string>();

            if (toHide != null && toHide.Count > 0)
            {
                Directory.CreateDirectory(RootDir);
                if (string.IsNullOrEmpty(state.SessionDir))
                {
                    state.SessionDir = Path.Combine(
                        RootDir, "hidden-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                }
                Directory.CreateDirectory(state.SessionDir);

                List<IconInfo> positions = null;
                DesktopView.TryRead(out positions);

                int counter = state.Moves.Count + state.Attrs.Count;
                foreach (DesktopItem item in toHide)
                {
                    if (!File.Exists(item.FullPath) && !Directory.Exists(item.FullPath))
                        continue;
                    if (IsAlreadyHidden(state, item.FullPath))
                        continue;

                    if (positions != null)
                    {
                        foreach (IconInfo icon in positions)
                        {
                            if (string.IsNullOrEmpty(icon.Name))
                                continue;
                            if (!string.Equals(
                                    icon.Name, item.DisplayName,
                                    StringComparison.OrdinalIgnoreCase))
                                continue;
                            if (HasPosition(state, icon.Name))
                                continue;

                            PosRecord pos = new PosRecord();
                            pos.Name = icon.Name;
                            pos.X = icon.X;
                            pos.Y = icon.Y;
                            state.Positions.Add(pos);
                        }
                    }

                    counter++;
                    string target = Path.Combine(
                        state.SessionDir,
                        counter.ToString("D3") + "_" +
                        SafeFileName(Path.GetFileName(item.FullPath)));

                    MoveRecord move = new MoveRecord();
                    move.Source = item.FullPath;
                    move.Target = target;
                    move.DisplayName = item.DisplayName;
                    state.Moves.Add(move);
                    SaveState(state);

                    if (TryMove(item.FullPath, target))
                    {
                        result.Moved++;
                        hiddenNames.Add(item.DisplayName);
                        DesktopView.NotifyItem(item.FullPath);
                        continue;
                    }

                    state.Moves.Remove(move);

                    try
                    {
                        FileAttributes original = File.GetAttributes(item.FullPath);
                        File.SetAttributes(
                            item.FullPath,
                            original | FileAttributes.Hidden | FileAttributes.System);

                        AttrRecord attr = new AttrRecord();
                        attr.Path = item.FullPath;
                        attr.Attributes = (int)original;
                        attr.DisplayName = item.DisplayName;
                        state.Attrs.Add(attr);
                        SaveState(state);

                        result.AttributeHidden++;
                        hiddenNames.Add(item.DisplayName);
                        DesktopView.NotifyItem(item.FullPath);
                    }
                    catch
                    {
                        SaveState(state);
                        result.Failed.Add(item.Label);
                    }
                }

                DesktopView.NotifyDirectory(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
                DesktopView.NotifyDirectory(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

                if (hiddenNames.Count > 0)
                    DesktopView.WaitForNames(hiddenNames, false, 8000);
            }

            if (restoredNames.Count > 0 && state.Positions.Count > 0)
                result.PositionsApplied = DesktopView.ApplyPositions(BuildPositions(state));

            result.RemainingHidden = state.Moves.Count + state.Attrs.Count;
            if (result.RemainingHidden == 0)
                DeleteState(state);

            return result;
        }

        private static bool IsAlreadyHidden(StateData state, string path)
        {
            foreach (MoveRecord move in state.Moves)
            {
                if (string.Equals(move.Source, path, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            foreach (AttrRecord attr in state.Attrs)
            {
                if (string.Equals(attr.Path, path, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool HasPosition(StateData state, string name)
        {
            foreach (PosRecord pos in state.Positions)
            {
                if (string.Equals(pos.Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static List<IconPosition> BuildPositions(StateData state)
        {
            List<IconPosition> positions = new List<IconPosition>();
            foreach (PosRecord record in state.Positions)
            {
                if (string.IsNullOrEmpty(record.Name))
                    continue;

                IconPosition position = new IconPosition();
                position.Name = record.Name;
                position.X = record.X;
                position.Y = record.Y;
                positions.Add(position);
            }
            return positions;
        }

        public static RestoreResult Restore()
        {
            RestoreResult result = new RestoreResult();
            if (!IsActive)
                return result;

            StateData state = LoadState();
            if (state == null)
            {
                try
                {
                    File.Move(StatePath, StatePath + ".bad-" + DateTime.Now.Ticks);
                }
                catch
                {
                }
                return result;
            }

            result.WasActive = true;
            result.PositionsTotal = state.Positions.Count;
            result.AutoArrange = state.AutoArrange || DesktopView.IsAutoArrange();

            List<string> restoredNames = new List<string>();
            List<MoveRecord> denied = new List<MoveRecord>();

            foreach (MoveRecord move in state.Moves)
            {
                bool targetExists = File.Exists(move.Target) || Directory.Exists(move.Target);
                if (!targetExists)
                    continue;

                bool sourceExists = File.Exists(move.Source) || Directory.Exists(move.Source);
                if (sourceExists)
                {
                    result.Failed.Add(Path.GetFileName(move.Source));
                    continue;
                }

                try
                {
                    string parent = Path.GetDirectoryName(move.Source);
                    if (!string.IsNullOrEmpty(parent))
                        Directory.CreateDirectory(parent);

                    if (Directory.Exists(move.Target))
                        Directory.Move(move.Target, move.Source);
                    else
                        File.Move(move.Target, move.Source);

                    result.FilesBack++;
                    restoredNames.Add(Path.GetFileNameWithoutExtension(move.Source));
                    DesktopView.NotifyItem(move.Source);
                }
                catch (UnauthorizedAccessException)
                {
                    // Общая папка рабочего стола доступна только на удаление.
                    // Вернуть туда файл можно лишь с правами администратора.
                    denied.Add(move);
                }
                catch
                {
                    result.Failed.Add(Path.GetFileName(move.Source));
                }
            }

            if (denied.Count > 0)
            {
                TryElevatedRestore(denied);

                foreach (MoveRecord move in denied)
                {
                    if (File.Exists(move.Target) || Directory.Exists(move.Target))
                    {
                        result.Failed.Add(Path.GetFileName(move.Source));
                    }
                    else
                    {
                        result.FilesBack++;
                        restoredNames.Add(Path.GetFileNameWithoutExtension(move.Source));
                        DesktopView.NotifyItem(move.Source);
                    }
                }
            }

            List<AttrRecord> failedAttrs = new List<AttrRecord>();
            foreach (AttrRecord attr in state.Attrs)
            {
                try
                {
                    if (!File.Exists(attr.Path) && !Directory.Exists(attr.Path))
                        continue;

                    File.SetAttributes(attr.Path, (FileAttributes)attr.Attributes);
                    result.AttributesRestored++;
                    DesktopView.NotifyItem(attr.Path);
                }
                catch
                {
                    failedAttrs.Add(attr);
                    result.Failed.Add(Path.GetFileName(attr.Path));
                }
            }

            DesktopView.NotifyDirectory(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            DesktopView.NotifyDirectory(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

            if (state.Positions.Count > 0)
            {
                List<string> names = new List<string>();
                List<IconPosition> positions = new List<IconPosition>();
                foreach (PosRecord record in state.Positions)
                {
                    if (string.IsNullOrEmpty(record.Name))
                        continue;

                    names.Add(record.Name);
                    IconPosition position = new IconPosition();
                    position.Name = record.Name;
                    position.X = record.X;
                    position.Y = record.Y;
                    positions.Add(position);
                }

                DesktopView.WaitForNames(names, true, 6000);
                result.PositionsApplied = DesktopView.ApplyPositions(positions);
                Thread.Sleep(150);
            }

            List<MoveRecord> remainingMoves = new List<MoveRecord>();
            foreach (MoveRecord move in state.Moves)
            {
                if (File.Exists(move.Target) || Directory.Exists(move.Target))
                    remainingMoves.Add(move);
            }

            state.Moves = remainingMoves;
            state.Attrs = failedAttrs;

            if (state.Moves.Count == 0 && state.Attrs.Count == 0)
            {
                DeleteState(state);
            }
            else
            {
                SaveState(state);
                result.StateKept = true;
            }

            return result;
        }

        /// <summary>
        /// Пытается вернуть файлы одним запуском с правами администратора.
        /// Нужно для элементов из общей папки рабочего стола.
        /// </summary>
        private static bool TryElevatedRestore(IList<MoveRecord> moves)
        {
            if (moves == null || moves.Count == 0)
                return true;

            string listPath = Path.Combine(
                Path.GetTempPath(),
                "DesktopIconsHider-restore-" + DateTime.Now.Ticks + ".txt");

            try
            {
                List<string> lines = new List<string>();
                foreach (MoveRecord move in moves)
                    lines.Add(Encode(move.Target) + "\t" + Encode(move.Source));

                File.WriteAllLines(listPath, lines.ToArray(), new UTF8Encoding(false));

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = Application.ExecutablePath;
                info.Arguments = "--restore-list \"" + listPath + "\"";
                info.UseShellExecute = true;
                info.Verb = "runas";
                info.WindowStyle = ProcessWindowStyle.Hidden;
                info.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);

                using (Process process = Process.Start(info))
                {
                    if (process == null)
                        return false;

                    if (!process.WaitForExit(120000))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }
                        return false;
                    }
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                try
                {
                    File.Delete(listPath);
                }
                catch
                {
                }
            }

            foreach (MoveRecord move in moves)
            {
                if (File.Exists(move.Target) || Directory.Exists(move.Target))
                    return false;
            }

            return true;
        }

        private static bool TryMove(string source, string target)
        {
            try
            {
                if (Directory.Exists(source))
                {
                    Directory.Move(source, target);
                    return true;
                }

                if (File.Exists(source))
                {
                    File.Move(source, target);
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private static string SafeFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return "item";

            StringBuilder builder = new StringBuilder(fileName.Length);
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in fileName)
            {
                bool bad = false;
                foreach (char x in invalid)
                {
                    if (c == x)
                    {
                        bad = true;
                        break;
                    }
                }
                builder.Append(bad ? '_' : c);
            }

            string value = builder.ToString();
            if (value.Length > 120)
                value = value.Substring(0, 120);
            return value;
        }

        private static void DeleteState(StateData state)
        {
            try
            {
                if (File.Exists(StatePath))
                    File.Delete(StatePath);
            }
            catch
            {
            }

            if (state != null && !string.IsNullOrEmpty(state.SessionDir))
            {
                try
                {
                    if (Directory.Exists(state.SessionDir) &&
                        Directory.GetFileSystemEntries(state.SessionDir).Length == 0)
                        Directory.Delete(state.SessionDir);
                }
                catch
                {
                }
            }
        }

        private static void SaveState(StateData state)
        {
            Directory.CreateDirectory(RootDir);

            List<string> lines = new List<string>();
            lines.Add("V1");
            lines.Add("SESSION\t" + Encode(state.SessionDir ?? string.Empty));
            lines.Add("AUTOARRANGE\t" + (state.AutoArrange ? "1" : "0"));

            foreach (PosRecord record in state.Positions)
            {
                lines.Add(
                    "POS\t" + Encode(record.Name) + "\t" +
                    record.X.ToString() + "\t" + record.Y.ToString());
            }

            foreach (MoveRecord record in state.Moves)
            {
                lines.Add(
                    "MOVE\t" + Encode(record.Source) + "\t" + Encode(record.Target) +
                    "\t" + Encode(record.DisplayName ?? string.Empty));
            }

            foreach (AttrRecord record in state.Attrs)
            {
                lines.Add(
                    "ATTR\t" + Encode(record.Path) + "\t" + record.Attributes.ToString() +
                    "\t" + Encode(record.DisplayName ?? string.Empty));
            }

            File.WriteAllLines(StatePath, lines.ToArray(), new UTF8Encoding(false));
        }

        private static StateData LoadState()
        {
            if (!File.Exists(StatePath))
                return null;

            StateData state = new StateData();
            string[] lines;
            try
            {
                lines = File.ReadAllLines(StatePath, Encoding.UTF8);
            }
            catch
            {
                return null;
            }

            try
            {
                foreach (string line in lines)
                {
                    if (string.IsNullOrEmpty(line) || line == "V1")
                        continue;

                    string[] parts = line.Split('\t');
                    if (parts.Length < 2)
                        continue;

                    if (parts[0] == "SESSION" && parts.Length >= 2)
                    {
                        state.SessionDir = Decode(parts[1]);
                    }
                    else if (parts[0] == "AUTOARRANGE" && parts.Length >= 2)
                    {
                        state.AutoArrange = parts[1] == "1";
                    }
                    else if (parts[0] == "POS" && parts.Length >= 4)
                    {
                        PosRecord record = new PosRecord();
                        record.Name = Decode(parts[1]);
                        record.X = int.Parse(parts[2]);
                        record.Y = int.Parse(parts[3]);
                        state.Positions.Add(record);
                    }
                    else if (parts[0] == "MOVE" && parts.Length >= 3)
                    {
                        MoveRecord record = new MoveRecord();
                        record.Source = Decode(parts[1]);
                        record.Target = Decode(parts[2]);
                        record.DisplayName =
                            parts.Length >= 4 ? Decode(parts[3]) : string.Empty;
                        state.Moves.Add(record);
                    }
                    else if (parts[0] == "ATTR" && parts.Length >= 3)
                    {
                        AttrRecord record = new AttrRecord();
                        record.Path = Decode(parts[1]);
                        record.Attributes = int.Parse(parts[2]);
                        record.DisplayName =
                            parts.Length >= 4 ? Decode(parts[3]) : string.Empty;
                        state.Attrs.Add(record);
                    }
                }
            }
            catch
            {
                return null;
            }

            return state;
        }

        private static string Encode(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
        }

        internal static string Decode(string value)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length >= 2 && args[0] == "--restore-list")
            {
                Environment.Exit(RestoreList(args[1]) ? 0 : 2);
                return;
            }

            Loc.Initialize(args);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "DesktopIconsHider-7C1B4E9A", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        Loc.T(
                            "Программа уже запущена. Её значок находится в области уведомлений рядом с часами.",
                            "The app is already running. Its icon is in the notification area next to the clock."),
                        Loc.T("Скрытие ярлыков", "Desktop Icons Hider"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                NativeMethods.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }

        /// <summary>
        /// Служебный режим: возвращает файлы, на которые не хватило прав
        /// обычному процессу. Запускается с повышением прав из HiderService.
        /// </summary>
        private static bool RestoreList(string listPath)
        {
            bool allRestored = true;
            try
            {
                foreach (string line in File.ReadAllLines(listPath, Encoding.UTF8))
                {
                    int separator = line.IndexOf('\t');
                    if (separator <= 0)
                        continue;

                    string target = HiderService.Decode(line.Substring(0, separator));
                    string source = HiderService.Decode(line.Substring(separator + 1));

                    try
                    {
                        string parent = Path.GetDirectoryName(source);
                        if (!string.IsNullOrEmpty(parent))
                            Directory.CreateDirectory(parent);

                        if (Directory.Exists(target))
                            Directory.Move(target, source);
                        else
                            File.Move(target, source);
                    }
                    catch
                    {
                        allRestored = false;
                    }
                }
            }
            catch
            {
                allRestored = false;
            }

            return allRestored;
        }
    }

    internal sealed class MainForm : Form
    {
        private const int HotkeyId = 0x4A21;
        private const uint VirtualKeyH = 0x48;

        private readonly CheckedListBox iconList;
        private readonly Button hideButton;
        private readonly Button restoreButton;
        private readonly Button toggleAllButton;
        private readonly Button refreshButton;
        private readonly CheckBox minimizeCheckBox;
        private readonly Label statusLabel;
        private readonly Label selectionLabel;
        private readonly Label hotkeyLabel;
        private readonly Label instructionsLabel;
        private readonly NotifyIcon trayIcon;
        private readonly ToolStripMenuItem trayHideItem;
        private readonly ToolStripMenuItem trayRestoreItem;
        private readonly ToolStripMenuItem trayOpenItem;
        private readonly ToolStripMenuItem trayExitItem;
        private readonly ToolStripMenuItem traySettingsItem;
        private readonly ToolStripMenuItem trayLanguageItem;
        private readonly ToolStripMenuItem trayRussianItem;
        private readonly ToolStripMenuItem trayEnglishItem;
        private readonly ToolStripMenuItem trayAboutItem;
        private readonly Icon iconVisible;
        private readonly Icon iconHidden;
        private readonly Icon formIcon;
        private readonly IntPtr iconVisibleHandle;
        private readonly IntPtr iconHiddenHandle;

        private List<DesktopItem> items = new List<DesktopItem>();
        private bool hotkeyRegistered;
        private IntPtr hotkeyHandle = IntPtr.Zero;
        private bool busy;
        private bool exiting;
        private bool startupDone;

        public MainForm()
        {
            Text = Loc.T("Скрытие ярлыков", "Desktop Icons Hider");
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(500, 690);
            BackColor = Color.FromArgb(247, 248, 250);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            instructionsLabel = new Label();
            instructionsLabel.Location = new Point(20, 14);
            instructionsLabel.Size = new Size(460, 52);
            instructionsLabel.ForeColor = Color.FromArgb(70, 74, 82);

            iconList = new CheckedListBox();
            iconList.Location = new Point(20, 70);
            iconList.Size = new Size(460, 345);
            iconList.CheckOnClick = true;
            iconList.IntegralHeight = false;
            iconList.HorizontalScrollbar = true;
            iconList.Font = new Font("Segoe UI", 10F);
            iconList.ItemCheck += IconListItemCheck;

            selectionLabel = new Label();
            selectionLabel.Location = new Point(20, 422);
            selectionLabel.Size = new Size(250, 27);
            selectionLabel.TextAlign = ContentAlignment.MiddleLeft;
            selectionLabel.ForeColor = Color.FromArgb(95, 99, 106);

            toggleAllButton = new Button();
            toggleAllButton.Location = new Point(280, 417);
            toggleAllButton.Size = new Size(200, 32);
            toggleAllButton.Text = Loc.T("Выделить все", "Select all");
            toggleAllButton.Click += delegate { ToggleAllChecks(); };

            hideButton = new Button();
            hideButton.Location = new Point(20, 453);
            hideButton.Size = new Size(460, 48);
            hideButton.FlatStyle = FlatStyle.Flat;
            hideButton.FlatAppearance.BorderSize = 0;
            hideButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 131, 255);
            hideButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(21, 91, 205);
            hideButton.BackColor = Color.FromArgb(31, 111, 235);
            hideButton.ForeColor = Color.White;
            hideButton.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            hideButton.Cursor = Cursors.Hand;
            hideButton.Click += delegate { HideUnselected(); };

            restoreButton = new Button();
            restoreButton.Location = new Point(20, 509);
            restoreButton.Size = new Size(460, 38);
            restoreButton.Text = Loc.T("Вернуть всё", "Restore all");
            restoreButton.Click += delegate { RestoreAll(false); };

            refreshButton = new Button();
            refreshButton.Location = new Point(20, 557);
            refreshButton.Size = new Size(130, 27);
            refreshButton.Text = Loc.T("Обновить список", "Refresh list");
            refreshButton.Click += delegate { ReloadItemsPreservingChecks(); UpdateSelectionLabel(); };

            minimizeCheckBox = new CheckBox();
            minimizeCheckBox.Location = new Point(160, 559);
            minimizeCheckBox.Size = new Size(320, 24);
            minimizeCheckBox.Text = Loc.T("Сворачивать окно в трей после скрытия", "Minimize to tray after hiding");
            minimizeCheckBox.Checked = true;

            statusLabel = new Label();
            statusLabel.Location = new Point(20, 591);
            statusLabel.Size = new Size(460, 56);
            statusLabel.ForeColor = Color.FromArgb(95, 99, 106);

            hotkeyLabel = new Label();
            hotkeyLabel.Location = new Point(20, 657);
            hotkeyLabel.Size = new Size(460, 20);
            hotkeyLabel.ForeColor = Color.FromArgb(120, 124, 131);

            IntPtr visibleHandle;
            IntPtr hiddenHandle;
            iconVisible = CreateIcon(false, out visibleHandle);
            iconHidden = CreateIcon(true, out hiddenHandle);
            iconVisibleHandle = visibleHandle;
            iconHiddenHandle = hiddenHandle;

            // Форма не берёт иконку из exe автоматически — задаём её явно,
            // иначе панель задач показывает стандартную иконку WinForms.
            formIcon = (Icon)iconVisible.Clone();
            Icon = formIcon;

            trayHideItem = new ToolStripMenuItem(Loc.T("Скрыть невыбранные", "Hide unselected"));
            trayHideItem.Click += delegate { HideUnselected(); };

            trayRestoreItem = new ToolStripMenuItem(Loc.T("Вернуть всё", "Restore all"));
            trayRestoreItem.Click += delegate { RestoreAll(false); };

            trayOpenItem = new ToolStripMenuItem(Loc.T("Открыть окно", "Open window"));
            trayOpenItem.Click += delegate { ShowWindow(); };

            trayExitItem = new ToolStripMenuItem(Loc.T("Выход", "Exit"));
            trayExitItem.Click += delegate { ExitApplication(); };

            trayRussianItem = new ToolStripMenuItem("Русский");
            trayRussianItem.Click += delegate { SetLanguage(false); };
            trayEnglishItem = new ToolStripMenuItem("English");
            trayEnglishItem.Click += delegate { SetLanguage(true); };

            trayLanguageItem = new ToolStripMenuItem(Loc.T("Язык", "Language"));
            trayLanguageItem.DropDownItems.Add(trayRussianItem);
            trayLanguageItem.DropDownItems.Add(trayEnglishItem);

            traySettingsItem = new ToolStripMenuItem(Loc.T("Настройки", "Settings"));
            traySettingsItem.DropDownItems.Add(trayLanguageItem);

            trayAboutItem = new ToolStripMenuItem(Loc.T("О программе", "About"));
            trayAboutItem.Click += delegate { ShowAbout(); };
            traySettingsItem.DropDownItems.Add(new ToolStripSeparator());
            traySettingsItem.DropDownItems.Add(trayAboutItem);

            trayRussianItem.Checked = !Loc.English;
            trayEnglishItem.Checked = Loc.English;

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(trayHideItem);
            trayMenu.Items.Add(trayRestoreItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayOpenItem);
            trayMenu.Items.Add(traySettingsItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayExitItem);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = iconVisible;
            trayIcon.Text = Loc.T("Ярлыки видны", "Icons are visible");
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += delegate { ShowWindow(); };

            Controls.Add(instructionsLabel);
            Controls.Add(iconList);
            Controls.Add(selectionLabel);
            Controls.Add(toggleAllButton);
            Controls.Add(hideButton);
            Controls.Add(restoreButton);
            Controls.Add(refreshButton);
            Controls.Add(minimizeCheckBox);
            Controls.Add(statusLabel);
            Controls.Add(hotkeyLabel);

            UpdateUi();
            ApplyDpiScale();
        }

        /// <summary>
        /// WinForms в этой конфигурации сообщает DeviceDpi=96, хотя шрифты
        /// рисуются с реальным DPI. Поэтому размеры элементов масштабируем сами.
        /// </summary>
        private void ApplyDpiScale()
        {
            float scale;
            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                    scale = graphics.DpiX / 96F;
            }
            catch
            {
                return;
            }

            if (scale <= 1.001F)
                return;

            SuspendLayout();
            foreach (Control control in Controls)
            {
                control.Location = new Point(
                    (int)Math.Round(control.Left * scale),
                    (int)Math.Round(control.Top * scale));
                control.Size = new Size(
                    (int)Math.Round(control.Width * scale),
                    (int)Math.Round(control.Height * scale));
            }

            ClientSize = new Size(
                (int)Math.Round(ClientSize.Width * scale),
                (int)Math.Round(ClientSize.Height * scale));
            ResumeLayout();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnsureHotkeyRegistered();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            EnsureHotkeyRegistered();

            if (startupDone)
                return;

            startupDone = true;

            if (HiderService.IsActive)
            {
                RestoreAll(true);
            }
            else
            {
                ReloadItems();
                SetStatus(
                    Loc.T(
                        "Отметьте галочками значки, которые нужно оставить, и нажмите «Скрыть невыбранные».",
                        "Check the icons you want to keep and click \"Hide unselected\"."),
                    Color.FromArgb(95, 99, 106));
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);

            if (Visible && startupDone && !busy)
                ReloadItems();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                if (HiderService.IsActive)
                    RestoreAll(false);
                else
                    HideUnselected();
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason != CloseReason.WindowsShutDown)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }

            if (HiderService.IsActive)
            {
                UseWaitCursor = true;
                RestoreResult result;
                try
                {
                    result = HiderService.Restore();
                }
                finally
                {
                    UseWaitCursor = false;
                }

                if (result.StateKept && exiting)
                {
                    DialogResult choice = MessageBox.Show(
                        this,
                        Loc.T(
                            "Не удалось вернуть некоторые значки: ",
                            "Some icons could not be restored: ") +
                        string.Join(", ", result.Failed.ToArray()) + "." + Environment.NewLine +
                        Loc.T(
                            "Закройте программы, которые их используют, и попробуйте ещё раз.",
                            "Close the programs using them and try again.") +
                        Environment.NewLine + Environment.NewLine +
                        Loc.T(
                            "Выйти всё равно? При следующем запуске программа попробует вернуть их снова.",
                            "Exit anyway? On the next start the app will try to restore them again."),
                        Loc.T("Скрытие ярлыков", "Desktop Icons Hider"),
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2);

                    if (choice != DialogResult.Yes)
                    {
                        e.Cancel = true;
                        exiting = false;
                        ReloadItems();
                        UpdateUi();
                        return;
                    }
                }
            }

            if (hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(hotkeyHandle, HotkeyId);
                hotkeyRegistered = false;
                hotkeyHandle = IntPtr.Zero;
            }

            trayIcon.Visible = false;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            trayIcon.Visible = false;
            trayIcon.Dispose();

            if (formIcon != null)
                formIcon.Dispose();

            if (iconVisibleHandle != IntPtr.Zero)
                NativeMethods.DestroyIcon(iconVisibleHandle);
            if (iconHiddenHandle != IntPtr.Zero)
                NativeMethods.DestroyIcon(iconHiddenHandle);

            base.OnFormClosed(e);
        }

        private void HideUnselected()
        {
            if (busy)
                return;

            if (HiderService.IsActive)
            {
                ApplySelection();
                return;
            }

            ReloadItemsPreservingChecks();

            List<DesktopItem> toHide = new List<DesktopItem>();
            for (int i = 0; i < iconList.Items.Count && i < items.Count; i++)
            {
                if (!iconList.GetItemChecked(i))
                    toHide.Add(items[i]);
            }

            if (toHide.Count == 0)
            {
                SetStatus(
                    Loc.T(
                        "Все значки отмечены — скрывать нечего. Снимите галочки с тех, которые нужно убрать.",
                        "All icons are checked — nothing to hide. Uncheck the ones you want to remove."),
                    Color.FromArgb(191, 105, 0));
                if (!Visible)
                    ShowWindow();
                return;
            }

            busy = true;
            UseWaitCursor = true;
            HideResult result;
            try
            {
                result = HiderService.Hide(toHide);
            }
            catch (Exception ex)
            {
                busy = false;
                UseWaitCursor = false;
                UpdateUi();
                SetStatus(
                    Loc.T("Не удалось скрыть значки: ", "Could not hide icons: ") + ex.Message,
                    Color.FromArgb(190, 40, 40));
                return;
            }
            finally
            {
                UseWaitCursor = false;
            }

            busy = false;
            ReloadItems();

            StringBuilder message = new StringBuilder();
            message.Append(Loc.T("Убрано значков: ", "Icons hidden: ")).Append(result.HiddenTotal).Append(".");
            if (result.AttributeHidden > 0)
                message.Append(Loc.T(" Из них скрыто атрибутами: ", " Hidden by attributes: ")).Append(result.AttributeHidden).Append(".");
            if (!result.PositionsSaved)
                message.Append(Loc.T(
                    " Позиции сохранить не удалось — после возврата значки могут встать иначе.",
                    " Could not save positions — icons may be placed differently after restore."));
            if (result.AutoArrange)
                message.Append(Loc.T(
                    " В Windows включено автоупорядочивание — точное расположение может не сохраниться.",
                    " Auto-arrange is enabled in Windows — the exact layout may not be preserved."));
            if (result.Failed.Count > 0)
                message.Append(Loc.T(" Не удалось убрать: ", " Could not remove: ")).Append(string.Join(", ", result.Failed.ToArray())).Append(".");

            SetStatus(
                message.ToString(),
                result.Failed.Count > 0 || !result.PositionsSaved
                    ? Color.FromArgb(191, 105, 0)
                    : Color.FromArgb(0, 122, 74));

            if (minimizeCheckBox.Checked)
                MinimizeToTray();
        }

        /// <summary>
        /// Применяет текущие галочки к активной сессии:
        /// отмеченные скрытые значки возвращает, снятые видимые — убирает.
        /// </summary>
        private void ApplySelection()
        {
            if (busy)
                return;

            List<DesktopItem> toHide = new List<DesktopItem>();
            List<string> toRestore = new List<string>();

            for (int i = 0; i < iconList.Items.Count && i < items.Count; i++)
            {
                DesktopItem item = items[i];
                bool keep = iconList.GetItemChecked(i);

                if (item.IsHidden)
                {
                    if (keep)
                        toRestore.Add(item.FullPath);
                }
                else if (!keep)
                {
                    toHide.Add(item);
                }
            }

            if (toHide.Count == 0 && toRestore.Count == 0)
            {
                SetStatus(
                    Loc.T(
                        "Изменений нет: все отмеченные значки уже на рабочем столе, а неотмеченные скрыты.",
                        "No changes: all checked icons are already on the desktop and unchecked ones are hidden."),
                    Color.FromArgb(95, 99, 106));
                return;
            }

            busy = true;
            UseWaitCursor = true;
            UpdateResult result;
            try
            {
                result = HiderService.ApplyChanges(toHide, toRestore);
            }
            catch (Exception ex)
            {
                busy = false;
                UseWaitCursor = false;
                UpdateUi();
                SetStatus(
                    Loc.T("Не удалось применить изменения: ", "Could not apply changes: ") + ex.Message,
                    Color.FromArgb(190, 40, 40));
                return;
            }
            finally
            {
                UseWaitCursor = false;
            }

            busy = false;
            ReloadItems();

            StringBuilder message = new StringBuilder();
            if (result.RestoredTotal > 0)
                message.Append(Loc.T("Возвращено значков: ", "Icons restored: ")).Append(result.RestoredTotal).Append(".");
            if (result.HiddenTotal > 0)
                message.Append(Loc.T(" Убрано значков: ", " Icons hidden: ")).Append(result.HiddenTotal).Append(".");
            if (result.PositionsApplied > 0)
                message.Append(Loc.T(" Позиции восстановлены: ", " Positions restored: ")).Append(result.PositionsApplied).Append(".");

            if (result.RemainingHidden > 0)
            {
                message.Append(Loc.T(" Скрытыми остаются: ", " Still hidden: "))
                    .Append(result.RemainingHidden)
                    .Append(Loc.T(
                        ". Поставьте галочки и нажмите «Применить выбор» ещё раз или «Вернуть всё».",
                        ". Check them and click \"Apply selection\" again or \"Restore all\"."));
            }
            else
            {
                message.Append(Loc.T(" Скрытых значков больше нет.", " No hidden icons remain."));
            }

            if (result.Failed.Count > 0)
            {
                message.Append(Loc.T(" Не удалось: ", " Failed: "))
                    .Append(string.Join(", ", result.Failed.ToArray()))
                    .Append(".");
            }

            SetStatus(
                message.ToString(),
                result.Failed.Count > 0
                    ? Color.FromArgb(191, 105, 0)
                    : Color.FromArgb(0, 122, 74));
        }

        private void RestoreAll(bool startup)
        {
            if (busy)
                return;

            if (!HiderService.IsActive)
            {
                if (!startup)
                    SetStatus(Loc.T("Скрытых значков нет.", "No hidden icons."), Color.FromArgb(95, 99, 106));
                UpdateUi();
                return;
            }

            busy = true;
            UseWaitCursor = true;
            RestoreResult result;
            try
            {
                result = HiderService.Restore();
            }
            catch (Exception ex)
            {
                busy = false;
                UseWaitCursor = false;
                UpdateUi();
                SetStatus(
                    Loc.T("Не удалось вернуть значки: ", "Could not restore icons: ") + ex.Message,
                    Color.FromArgb(190, 40, 40));
                return;
            }
            finally
            {
                UseWaitCursor = false;
            }

            busy = false;
            ReloadItems();

            StringBuilder message = new StringBuilder();
            message.Append(Loc.T("Возвращено значков: ", "Icons restored: ")).Append(result.FilesBack + result.AttributesRestored).Append(".");
            if (result.PositionsTotal > 0)
            {
                message.Append(Loc.T(" Позиции восстановлены: ", " Positions restored: "))
                    .Append(result.PositionsApplied).Append(Loc.T(" из ", " of ")).Append(result.PositionsTotal).Append(".");
            }
            if (result.AutoArrange)
                message.Append(Loc.T(
                    " В Windows включено автоупорядочивание — расположение могло выровняться.",
                    " Auto-arrange is enabled in Windows — the layout may have been aligned."));
            if (result.Failed.Count > 0)
            {
                message.Append(Loc.T(" Не удалось вернуть: ", " Could not restore: "))
                    .Append(string.Join(", ", result.Failed.ToArray()))
                    .Append(Loc.T(". Нажмите «Вернуть всё» ещё раз.", ". Click \"Restore all\" again."));
            }

            if (result.StateKept && !Visible)
                ShowWindow();

            SetStatus(
                message.ToString(),
                result.StateKept ? Color.FromArgb(191, 105, 0) : Color.FromArgb(0, 122, 74));
        }

        private void ReloadItems()
        {
            items = BuildFullItems();

            iconList.BeginUpdate();
            iconList.Items.Clear();
            foreach (DesktopItem item in items)
                iconList.Items.Add(item.Label, !item.IsHidden);
            iconList.EndUpdate();

            UpdateSelectionLabel();
            UpdateUi();

            if (HiderService.IsActive)
            {
                SetStatus(
                    Loc.T(
                        "Скрытые значки показаны в списке без галочек. Поставьте галочки на нужных и нажмите «Применить выбор», чтобы вернуть их.",
                        "Hidden icons are shown in the list without checkmarks. Check the ones you want and click \"Apply selection\" to restore them."),
                    Color.FromArgb(191, 105, 0));
            }
            else if (items.Count == 0 && DesktopIcons.IsGloballyHidden())
            {
                SetStatus(
                    Loc.T(
                        "Значки рабочего стола сейчас отключены средствами Windows. Включите их: правый клик по рабочему столу → «Вид» → «Показывать значки рабочего стола».",
                        "Desktop icons are currently disabled by Windows. Enable them: right-click the desktop → \"View\" → \"Show desktop icons\"."),
                    Color.FromArgb(191, 105, 0));
            }
        }

        /// <summary>
        /// Видимые значки плюс скрытые в текущей сессии, с общими подписями.
        /// </summary>
        private List<DesktopItem> BuildFullItems()
        {
            List<DesktopItem> all = DesktopEnumerator.GetItems();

            HashSet<string> known =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DesktopItem item in all)
                known.Add(item.FullPath);

            foreach (DesktopItem hidden in HiderService.GetHiddenItems())
            {
                if (known.Contains(hidden.FullPath))
                    continue;

                all.Add(hidden);
                known.Add(hidden.FullPath);
            }

            DesktopEnumerator.AssignLabels(all);
            all.Sort(delegate(DesktopItem a, DesktopItem b)
            {
                return StringComparer.CurrentCultureIgnoreCase.Compare(a.DisplayName, b.DisplayName);
            });
            return all;
        }

        private void ReloadItemsPreservingChecks()
        {
            HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < items.Count; i++)
            {
                known.Add(items[i].FullPath);
                if (i < iconList.Items.Count && iconList.GetItemChecked(i))
                    kept.Add(items[i].FullPath);
            }

            List<DesktopItem> fresh = BuildFullItems();
            items = fresh;

            iconList.BeginUpdate();
            iconList.Items.Clear();
            foreach (DesktopItem item in fresh)
            {
                // Новые видимые значки по умолчанию остаются,
                // новые скрытые — без галочки.
                bool check = known.Contains(item.FullPath)
                    ? kept.Contains(item.FullPath)
                    : !item.IsHidden;
                iconList.Items.Add(item.Label, check);
            }
            iconList.EndUpdate();

            UpdateSelectionLabel();
            UpdateUi();
        }

        private void ToggleAllChecks()
        {
            bool allChecked =
                iconList.Items.Count > 0 && iconList.CheckedItems.Count >= iconList.Items.Count;
            SetAllChecks(!allChecked);
        }

        private void SetAllChecks(bool value)
        {
            for (int i = 0; i < iconList.Items.Count; i++)
                iconList.SetItemChecked(i, value);
            UpdateSelectionLabel();
        }

        private void IconListItemCheck(object sender, ItemCheckEventArgs e)
        {
            int checkedCount = iconList.CheckedItems.Count;
            if (e.NewValue == CheckState.Checked)
                checkedCount++;
            else
                checkedCount--;
            ShowSelectionCount(checkedCount);
        }

        private void UpdateSelectionLabel()
        {
            ShowSelectionCount(iconList.CheckedItems.Count);
        }

        private void ShowSelectionCount(int checkedCount)
        {
            int total = items.Count;
            if (total == 0)
            {
                selectionLabel.Text = Loc.T("На рабочем столе нет доступных значков", "No icons available on the desktop");
                toggleAllButton.Text = Loc.T("Выделить все", "Select all");
                return;
            }

            toggleAllButton.Text = checkedCount >= total
                ? Loc.T("Снять все", "Deselect all")
                : Loc.T("Выделить все", "Select all");

            if (checkedCount >= total)
                selectionLabel.Text = Loc.T("Останутся все ", "All ") + total + Loc.T(" значков", " icons will remain");
            else
                selectionLabel.Text = Loc.T("Останется: ", "Will remain: ") + checkedCount + Loc.T(" из ", " of ") + total;
        }

        private void UpdateUi()
        {
            bool active = HiderService.IsActive;

            hideButton.Enabled = !busy && items.Count > 0;
            hideButton.Text = active ? Loc.T("Применить выбор", "Apply selection") : Loc.T("Скрыть невыбранные", "Hide unselected");
            restoreButton.Enabled = !busy && active;
            iconList.Enabled = !busy;
            toggleAllButton.Enabled = !busy;
            refreshButton.Enabled = !busy;

            trayHideItem.Enabled = !busy && !active;
            trayRestoreItem.Enabled = active;
            traySettingsItem.Enabled = !busy;

            trayIcon.Icon = active ? iconHidden : iconVisible;
            trayIcon.Text = Loc.T(active ? "Ярлыки скрыты" : "Ярлыки видны", active ? "Icons are hidden" : "Icons are visible");

            instructionsLabel.Text = active
                ? Loc.T(
                      "Скрытые значки показаны в списке без галочек. Поставьте галочку " +
                      "на тех, которые нужно вернуть, снимите — с тех, которые нужно убрать, " +
                      "и нажмите «Применить выбор».",
                      "Hidden icons are shown in the list without checkmarks. Put a checkmark on those you want to restore, remove it from those you want to hide, and click \"Apply selection\"."
                  )
                : Loc.T(
                      "Галочками отметьте значки, которые должны ОСТАТЬСЯ на рабочем столе. " +
                      "Остальные программа уберёт в служебную папку (файлы не удаляются) " +
                      "и вернёт вместе с прежним расположением по кнопке «Вернуть всё».",
                      "Put a checkmark next to the icons that should REMAIN on the desktop. Other icons will be moved to the service folder (files are not deleted) and returned to their original positions via the \"Restore all\" button."
                  );

            if (active)
            {
                statusLabel.ForeColor = Color.FromArgb(191, 105, 0);
                if (statusLabel.Text.Length == 0)
                    statusLabel.Text = Loc.T(
                        "Ярлыки скрыты. Отметьте нужные и нажмите «Применить выбор» или верните всё через Ctrl+Alt+H.",
                        "Icons are hidden. Check the ones you need and click \"Apply selection\", or restore all with Ctrl+Alt+H.");
            }

            hotkeyLabel.Text = hotkeyRegistered
                ? Loc.T("Горячая клавиша: Ctrl+Alt+H — скрыть невыбранные или вернуть всё", "Hotkey: Ctrl+Alt+H - hide unselected or restore all")
                : Loc.T("Горячая клавиша недоступна: сочетание занято другой программой", "Hotkey unavailable: combination occupied by another program");
        }

        private void SetLanguage(bool englishUi)
        {
            Loc.SetEnglish(englishUi);

            Text = Loc.T("Скрытие ярлыков", "Desktop Icons Hider");
            trayHideItem.Text = Loc.T("Скрыть невыбранные", "Hide unselected");
            trayRestoreItem.Text = Loc.T("Вернуть всё", "Restore all");
            trayOpenItem.Text = Loc.T("Открыть окно", "Open window");
            trayExitItem.Text = Loc.T("Выход", "Exit");
            traySettingsItem.Text = Loc.T("Настройки", "Settings");
            trayLanguageItem.Text = Loc.T("Язык", "Language");
            trayAboutItem.Text = Loc.T("О программе", "About");
            trayRussianItem.Checked = !englishUi;
            trayEnglishItem.Checked = englishUi;
            refreshButton.Text = Loc.T("Обновить список", "Refresh list");
            minimizeCheckBox.Text = Loc.T("Сворачивать окно в трей после скрытия", "Minimize to tray after hiding");

            UpdateSelectionLabel();
            UpdateUi();
        }

        private void ShowAbout()
        {
            string text =
                "Desktop Icons Hider " + Application.ProductVersion + Environment.NewLine +
                Environment.NewLine +
                Loc.T(
                    "Небольшая утилита для Windows, которая скрывает на время значки рабочего стола перед записью видео или созданием скриншотов, а затем восстанавливает их в исходное положение. Выбранные значки остаются на рабочем столе.",
                    "A small Windows utility that temporarily hides desktop icons before recording video or taking screenshots, then restores them to their original positions. Chosen icons stay on the desktop.") +
                Environment.NewLine + Environment.NewLine +
                Loc.T("Лицензия: MIT", "License: MIT") + Environment.NewLine +
                "https://github.com/RusFus/desktop-icons-hider";

            MessageBox.Show(
                text,
                Loc.T("О программе", "About"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void SetStatus(string text, Color color)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }

        private void EnsureHotkeyRegistered()
        {
            if (hotkeyRegistered && hotkeyHandle == Handle)
                return;

            if (hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(hotkeyHandle, HotkeyId);
                hotkeyRegistered = false;
                hotkeyHandle = IntPtr.Zero;
            }

            hotkeyRegistered = NativeMethods.RegisterHotKey(
                Handle,
                HotkeyId,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
                VirtualKeyH);

            if (hotkeyRegistered)
                hotkeyHandle = Handle;
        }

        private void MinimizeToTray()
        {
            Hide();
        }

        private void ShowWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void ExitApplication()
        {
            if (busy)
                return;

            exiting = true;
            Close();
        }

        private static Icon CreateIcon(bool hidden, out IntPtr handle)
        {
            Bitmap bitmap = new Bitmap(32, 32);
            try
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.Clear(Color.Transparent);

                    try
                    {
                        using (Icon appIcon =
                            Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                        {
                            graphics.DrawIcon(
                                appIcon ?? SystemIcons.Application,
                                new Rectangle(0, 0, 32, 32));
                        }
                    }
                    catch
                    {
                        graphics.DrawIcon(
                            SystemIcons.Application, new Rectangle(0, 0, 32, 32));
                    }

                    if (hidden)
                    {
                        using (SolidBrush badge =
                            new SolidBrush(Color.FromArgb(211, 118, 27)))
                            graphics.FillEllipse(badge, 17f, 17f, 15f, 15f);

                        using (Pen border = new Pen(Color.White, 2f))
                            graphics.DrawEllipse(border, 17f, 17f, 15f, 15f);

                        using (Pen slash = new Pen(Color.White, 2.4f))
                        {
                            slash.StartCap = LineCap.Round;
                            slash.EndCap = LineCap.Round;
                            graphics.DrawLine(slash, 21f, 29f, 29f, 21f);
                        }
                    }
                }

                handle = bitmap.GetHicon();
            }
            finally
            {
                bitmap.Dispose();
            }

            return Icon.FromHandle(handle);
        }
    }
}
