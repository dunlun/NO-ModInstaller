using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

#if !QT_BRIDGE
partial class Pack {
    const string LauncherFile="NO-ModInstaller.exe";
    internal Release LauncherRelease() {
        return NewerLauncher(Fetch(Repo));
    }
    internal Release NewerLauncher(Release release) {
        if(release==null || release.draft || release.prerelease ||
           !Regex.IsMatch(release.tag_name??"",@"\Av[0-9]+\.[0-9]+\.[0-9]+\z"))
            throw new InvalidDataException("Invalid launcher release.");
        if(Number(release.tag_name.Substring(1))<=Number(Version)) return null;
        LauncherAsset(release);
        return release;
    }
    static Asset LauncherAsset(Release release) {
        Asset file=null;
        foreach(var asset in release.assets??new Asset[0]) {
            if(asset==null || asset.name!=LauncherFile) continue;
            if(file!=null) throw new InvalidDataException("Duplicate launcher asset.");
            file=asset;
        }
        if(file==null || file.size<=0 || file.size>33554432 ||
           !Regex.IsMatch(file.digest??"",@"\Asha256:[0-9a-f]{64}\z"))
            throw new InvalidDataException("Missing launcher or SHA-256.");
        return file;
    }
    internal void UpdateLauncher(Release release,string folder) {
        var file=LauncherAsset(release);
        using(var stream=Download(Repo,release.tag_name,LauncherFile,file.digest)) {
            if(stream.Length!=file.size) throw new InvalidDataException("Incomplete download.");
            LauncherSwap.Start(stream,release.tag_name,folder);
        }
    }
}

partial class Launcher {
    readonly Pack launcherFeed=new Pack();
    Pack.Release available;
    bool checking;
    static string restartFolder;

    void ShowLauncherVersion() {
        subtitle.Text=checking?Lang.Text("Checking launcher..."):
            available==null?"v"+launcherFeed.Version+"  ·  "+Lang.Text("Check launcher"):
            Lang.Text("Update launcher to {0}",available.tag_name);
        subtitle.Enabled=!checking && !String.IsNullOrEmpty(launcherFeed.Repo);
        windowTips.SetToolTip(subtitle,Lang.Text("Installed launcher: {0}",launcherFeed.Version));
    }
    async void StartLauncherCheck() { await CheckLauncher(false); }
    async Task CheckLauncher(bool manual) {
        if(checking || (manual && busy) || String.IsNullOrEmpty(launcherFeed.Repo)) return;
        if(available==null) {
            checking=true;
            ShowLauncherVersion();
            try { available=await Task.Run(()=>launcherFeed.LauncherRelease()); }
            catch(Exception e) {
                if(manual && !IsDisposed) MessageBox.Show(this,Lang.Text("Could not check the launcher.")+
                    "\n"+Lang.Error(e.Message),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return;
            } finally {
                checking=false;
                if(!IsDisposed) ShowLauncherVersion();
            }
        }
        if(!manual || IsDisposed || busy) return;
        if(available==null) {
            status.Set(()=>Lang.Text("Launcher {0} is up to date.",launcherFeed.Version));
            return;
        }
        if(MessageBox.Show(this,Lang.Text("Update launcher from v{0} to {1} and restart?\nYour modpacks and settings will stay in place.",
            launcherFeed.Version,available.tag_name),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
        string game=folder.Text;
        busy=true;
        Enabled=false;
        status.Set("Downloading and verifying launcher...");
        try {
            await Task.Run(()=>launcherFeed.UpdateLauncher(available,game));
        } catch(Exception e) {
            busy=false;
            Enabled=true;
            available=null;
            ShowLauncherVersion();
            status.Set("Launcher update failed.");
            MessageBox.Show(this,Lang.Text("Launcher update failed.")+"\n"+Lang.Error(e.Message)+"\n"+
                Lang.Text("Check your connection and folder write permissions."),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        busy=false;
        Close();
    }
}

#endif
// The verified new EXE runs beside the old one until Windows releases its file lock.
// Only the running parent can be replaced. No destination path is accepted from arguments.
static class LauncherSwap {
    static string Helper(string path,string id) { return path+"."+id+".exe"; }
    static string Signal(string id) { return @"Local\NO-ModInstaller-ready-"+id; }
    internal static void Start(Stream data,string tag,string folder) {
        string id=Guid.NewGuid().ToString("N");
        string staged=Helper(Application.ExecutablePath,id);
        bool created=false,started=false;
        try {
            using(var output=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                created=true;
                data.CopyTo(output);
                output.Flush(true);
            }
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Signal(id)))
            using(var parent=Process.GetCurrentProcess()) {
                var start=new ProcessStartInfo(staged,"--apply-update "+parent.Id+" "+id+" "+tag){UseShellExecute=false};
                start.EnvironmentVariables["NO_UPDATE_FOLDER"]=folder;
                using(var child=Process.Start(start)) {
                    if(!ready.WaitOne(15000)) throw new IOException("Launcher restart timed out.");
                    started=true;
                }
            }
        } finally {
            if(created && !started) try { File.Delete(staged); } catch(IOException) {}
        }
    }
    internal static bool Handle(string[] args) {
        string self=Application.ExecutablePath;
        Guid token;
        if(args.Length==2 && args[0]=="--updated" && Guid.TryParseExact(args[1],"N",out token)) {
            string helper=Helper(self,args[1]);
            for(int i=0;i<30;i++) {
                try { File.Delete(helper); break; }
                catch(IOException) { Thread.Sleep(50); }
                catch(UnauthorizedAccessException) { break; }
            }
            return false;
        }
        if(args.Length==0 || args[0]!="--apply-update") return false;
        int pid;
        if(args.Length!=4 || !Int32.TryParse(args[1],out pid) ||
            !Guid.TryParseExact(args[2],"N",out token) ||
#if QT_BRIDGE
            args[3]!="v"+QtBridge.Version) return true;
#else
            args[3]!="v"+new Pack().Version) return true;
#endif
        string id=args[2],target;
        try {
            using(var parent=Process.GetProcessById(pid))
            using(var ready=EventWaitHandle.OpenExisting(Signal(id))) {
                target=parent.MainModule.FileName;
                if(!String.Equals(self,Helper(target,id),StringComparison.OrdinalIgnoreCase)) return true;
                ready.Set();
                if(!parent.WaitForExit(30000)) return true;
            }
            Replace(self,target,id,()=>Process.Start(new ProcessStartInfo(target,"--updated "+id){UseShellExecute=false}).Dispose());
        } catch(Exception e) {
#if QT_BRIDGE
            MessageBox.Show(e.Message,"NO-ModInstaller");
#else
            MessageBox.Show(Lang.Text("Launcher update failed.")+"\n"+e.Message,"NO-ModInstaller");
#endif
        }
        return true;
    }
    internal static void Replace(string source,string target,string id,Action restart) {
        string next=source+".new",backup=target+"."+id+".bak";
        File.Copy(source,next);
        try {
            File.Replace(next,target,backup);
            try { restart(); }
            catch {
                File.Replace(backup,target,null);
                throw;
            }
            try { File.Delete(backup); } catch(IOException) {} catch(UnauthorizedAccessException) {}
        } finally { if(File.Exists(next)) File.Delete(next); }
    }
}
