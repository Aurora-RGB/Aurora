using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Management.Automation;
using ExeMover;

const int csidlCommonStartmenu = 0x16; // All Users\Start Menu
const int csidlStartmenu = 0xb;

var globalStartup = new StringBuilder(260);
SHGetSpecialFolderPath(IntPtr.Zero, globalStartup, csidlCommonStartmenu, false);

var userStartup = new StringBuilder(260);
SHGetSpecialFolderPath(IntPtr.Zero, userStartup, csidlStartmenu, false);

string[] startPaths =
[
    Path.Combine(globalStartup.ToString(), "Programs"),
    Path.Combine(userStartup.ToString(), "Programs")
];

string[] shortcutNames = ["Aurora.lnk", "Aurora - Shortcut.lnk", "Aurora.exe - Shortcut.lnk"];

var auroraShortcutPaths = (from startPath in startPaths
    from shortcutName in shortcutNames
    select Path.Combine(startPath, shortcutName)).ToList();

var currentPath = Path.GetDirectoryName(Environment.ProcessPath);
if (currentPath == null)
{
    Process.Start("AuroraRgb.exe");
    return;
}

var script = EmbeddedResource_Script.replaceShortcuts_ps1.ReadAllText();

var newPath = Path.Combine(currentPath, "AuroraRgb.exe");

var powershell = PowerShell.Create().AddScript(script);

powershell.Streams.Verbose.DataAdded += (_, eventArgs) =>
{
    Console.WriteLine(powershell.Streams.Verbose[eventArgs.Index]);
};
powershell.Streams.Debug.DataAdded += (_, eventArgs) =>
{
    Console.WriteLine(powershell.Streams.Debug[eventArgs.Index]);
};
powershell.Streams.Information.DataAdded += (_, eventArgs) =>
{
    Console.WriteLine(powershell.Streams.Information[eventArgs.Index]);
};
powershell.Streams.Warning.DataAdded += (_, eventArgs) =>
{
    Console.Error.WriteLine(powershell.Streams.Warning[eventArgs.Index]);
};
powershell.Streams.Error.DataAdded += (_, eventArgs) =>
{
    Console.Error.WriteLine(powershell.Streams.Error[eventArgs.Index]);
};

powershell.AddParameter("TargetPath", newPath);
powershell.AddParameter("LnkFiles", auroraShortcutPaths);
var psObjects = powershell.Invoke();
foreach (var psObject in psObjects)
{
    Console.WriteLine(psObject);
}

Process.Start("AuroraRgb.exe");
return;

[DllImport("shell32.dll")]
static extern bool SHGetSpecialFolderPath(IntPtr hndOwner,
    [Out] StringBuilder lpszPath, int nFolder, bool fCreate);
