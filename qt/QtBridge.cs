using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyTitle("NO-ModInstaller Qt launcher")]
static class QtBridge {
    internal const string Version="2.0.0";
    [STAThread] static int Main(string[] args) {
        if(LauncherSwap.Handle(args)) return 0;
        try {
            string app=Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                "Programs","NO-ModInstaller-Qt","NO-ModInstaller-Qt.exe");
            if(File.Exists(app)) {
                var v=FileVersionInfo.GetVersionInfo(app);
                if(new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart,v.FilePrivatePart)>=new Version(2,0,0,1)) {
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
        } catch(Exception e) {MessageBox.Show(e.Message,"NO-ModInstaller");return 1;}
    }
}
