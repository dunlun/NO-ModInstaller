using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyVersion("0.9.0.0")]
[assembly: AssemblyTitle("DNL — DunluN's Mod Launcher")]
static class QtBridge {
    internal const string Version="0.9.0";
    [STAThread] static int Main(string[] args) {
        if(LauncherSwap.Handle(args)) return 0;
        try {
            string app=Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA"),"Programs","DNL","DNL.exe");
            string folder=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\dunlun\DNL","InstallDir",null) as string;
            if(!String.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder,"DNL.exe"))) app=Path.Combine(folder,"DNL.exe");
            if(File.Exists(app)) {
                var v=FileVersionInfo.GetVersionInfo(app);
                if(v.FileMajorPart==0 && new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart)>=new Version(Version)) {
                    Process.Start(new ProcessStartInfo(app){UseShellExecute=false}).Dispose();
                    return 0;
                }
            }
            string setup=Path.Combine(Path.GetTempPath(),"NO-Qt-"+Guid.NewGuid().ToString("N")+".exe");
            try {
                using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("setup"))
                using(var file=File.Open(setup,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    data.CopyTo(file);
                using(var child=Process.Start(new ProcessStartInfo(setup){UseShellExecute=false})) {
                    child.WaitForExit();
                    if(child.ExitCode!=0) throw new IOException("Setup failed. Run the launcher again to retry.");
                }
            } finally {try {File.Delete(setup);} catch(IOException) {}}
            return 0;
        } catch(Exception e) {MessageBox.Show(e.Message,"DNL");return 1;}
    }
}
