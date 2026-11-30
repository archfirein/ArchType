using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
[assembly: AssemblyTitle("ArchType Setup")]
[assembly: AssemblyProduct("ArchType")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
static class Installer {
    internal static string InstallTo(string directory, string shortcutPath) {
        Directory.CreateDirectory(directory);
        string destination = Path.Combine(directory, "ArchType.exe");
        // Stage the complete application before replacing an existing installation.
        string staging = Path.Combine(directory, "ArchType-" + Guid.NewGuid().ToString("N") + ".tmp");
        try {
            using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArchType.exe"))
            using (FileStream output = File.Create(staging)) input.CopyTo(output);
            if (File.Exists(destination)) File.Replace(staging, destination, null);
            else File.Move(staging, destination);
        } finally { if (File.Exists(staging)) File.Delete(staging); }
        object shellObject = null, shortcutObject = null;
        try {
            shellObject = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic shell = shellObject;
            shortcutObject = shell.CreateShortcut(shortcutPath);
            dynamic shortcut = shortcutObject;
            shortcut.TargetPath = destination;
            shortcut.WorkingDirectory = directory;
            shortcut.IconLocation = destination + ",0";
            shortcut.Description = "ArchType typing practice";
            shortcut.Save();
        } finally {
            if (shortcutObject != null) Marshal.FinalReleaseComObject(shortcutObject);
            if (shellObject != null) Marshal.FinalReleaseComObject(shellObject);
        }
        return destination;
    }
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        if (MessageBox.Show("Install ArchType for the current user and add a Start menu shortcut?", "ArchType Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try {
            string destination = InstallTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ArchType"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ArchType.lnk"));
            Process.Start(destination);
        } catch (Exception e) { MessageBox.Show("ArchType could not be installed. Close the application if it is running, then try again.\n\n" + e.Message, "ArchType Setup", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
