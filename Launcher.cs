using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

class Pack {
    public const string Plugins = "BepInEx/plugins/";
    public const string Evil = Plugins+"CNO-EVIL/CNOEVIL.dll";
    public const string Core = "BepInEx/core/BepInEx.dll";
    public static readonly string[] Personal = { Plugins+"NO-GPD/NO-GPD.dll",
        Plugins+"CNO-Extensions/CnoExtensions.dll", Plugins+"CNO-Extensions/ChakraPetch-SemiBold.ttf",
        Plugins+"CNO-Extensions/chakrapetch-OFL.txt" };
    public Dictionary<string,byte[]> Files = new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
    public string Version, Repo, EvilVersion = "1.1.9", Warning = "";
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    const string Profile="Profiles/Aryx/NO-GPD.dll";
    public bool Bundled;
    public string Aryx, Blue, Frame;
    byte[] graphics;
    public Pack() {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        using(var reader = new StreamReader(Resource("feed"))) {
            Version = reader.ReadLine(); Repo = reader.ReadLine();
        }
        using(var stream = Resource("pack")) ReadPack(stream);
    }
    void ReadPack(Stream stream) {
        var files=new List<string>(Personal){Profile};
        Read(stream,files.ToArray());
    }
    void Read(Stream stream, string[] required) {
        var result = new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
        using(var zip = new ZipArchive(stream,ZipArchiveMode.Read)) {
            foreach(var entry in zip.Entries) {
                string path = entry.FullName.Replace('\\','/');
                if(Array.IndexOf(required,path)<0 && !(required[0]==Core &&
                    Regex.IsMatch(path,@"\ABepInEx/core/[A-Za-z0-9._-]+\.(dll|xml)\z"))) continue;
                if(entry.Length<=0 || entry.Length>33554432 || result.Count>100) throw new InvalidDataException(path);
                using(var data = new MemoryStream())
                using(var source = entry.Open()) {
                    source.CopyTo(data); result.Add(path,data.ToArray());
                }
            }
        }
        foreach(string path in required)
            if(!result.ContainsKey(path)) throw new InvalidDataException("Missing: "+path);
        foreach(var pair in result) Files[pair.Key]=pair.Value;
    }
    static WebClient Client() {
        var client = new WebClient();
        client.Headers["User-Agent"]="NO-ModInstaller/1.0";
        return client;
    }
    static string Hash(byte[] bytes) {
        using(var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    static Stream Download(string repo,string tag,string asset,string digest) {
        if(!Regex.IsMatch(digest??"", @"\Asha256:[a-f0-9]{64}\z")) throw new InvalidDataException("Missing GitHub SHA-256");
        var dir = Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NO-ModInstaller","cache"));
        string file = Path.Combine(dir.FullName,digest.Substring(7)+Path.GetExtension(asset));
        byte[] bytes = File.Exists(file)?File.ReadAllBytes(file):null;
        if(bytes==null || "sha256:"+Hash(bytes)!=digest) {
            using(var client=Client()) bytes=client.DownloadData("https://github.com/"+repo+"/releases/download/"+Uri.EscapeDataString(tag)+"/"+asset);
            if("sha256:"+Hash(bytes)!=digest) throw new InvalidDataException("Checksum failed: "+asset);
            File.WriteAllBytes(file,bytes);
        }
        return new MemoryStream(bytes);
    }
    public class Release {
        public string tag_name {get;set;}
        public Asset[] assets {get;set;}
    }
    public class Asset {
        public string name {get;set;}
        public string digest {get;set;}
    }
    const string Author = "croezus/CNO-EVIL";
    static Dictionary<string,Release> releases=new Dictionary<string,Release>();
    public static void ResetChecks() { releases.Clear(); }
    protected virtual Release Fetch(string repo) {
        Release result;
        if(releases.TryGetValue(repo,out result)) return result;
        try {
            using(var client=Client()) result=new JavaScriptSerializer().Deserialize<Release>(
                client.DownloadString("https://api.github.com/repos/"+repo+"/releases/latest"));
        } catch(WebException e) {
            var response=e.Response as HttpWebResponse;
            if(response!=null && response.Headers["X-RateLimit-Remaining"]=="0")
                throw new IOException("GitHub update limit reached. Try later. You can still switch local packs.");
            if(response==null || response.StatusCode!=HttpStatusCode.NotFound || repo!=Repo) throw;
            result=null;
        }
        releases[repo]=result;
        return result;
    }
    void LatestPack(string repo) {
        Release release=Fetch(repo);
        if(release==null) {Bundled=true; return;}
        foreach(var a in release.assets) {
            var m = Regex.Match(a.name,@"^NO-ModPack-([0-9.]+)\.zip$");
            if(!m.Success) continue;
            string v=m.Groups[1].Value;
            if(new Version(v)<=new Version(Version)) return;
            using(var s=Download(repo,release.tag_name,a.name,a.digest)) ReadPack(s);
            Version=v;
            return;
        }
        throw new InvalidDataException("No matching release ZIP in "+repo);
    }
    string Community(string repo,string pattern,bool setup=false) {
        var release=Fetch(repo);
        foreach(var asset in release.assets) {
            var match=Regex.Match(asset.name,pattern);
            if(!match.Success) continue;
            using(var bytes=(MemoryStream)Download(repo,release.tag_name,asset.name,asset.digest)) {
                if(setup) graphics=bytes.ToArray();
                else Files.Add(Plugins+asset.name,bytes.ToArray());
            }
            return match.Groups[1].Value;
        }
        throw new IOException("Unexpected release layout: "+repo);
    }
    bool includeEvil=true;
    public void Refresh(bool aryx=false,bool blue=false,bool frame=false,bool evil=true) {
        includeEvil=evil;
        if(evil && !String.IsNullOrEmpty(Repo)) {
            try { LatestPack(Repo); } catch(Exception e) { Warning="Pack update failed: "+e.Message; }
        }
        if(evil && !Files.ContainsKey(Evil))
            using(var s=Download(Author,"v1.1.9","CNO-EVIL-v1.1.9.zip","sha256:da975c41971a32e139edc0f1c0490be4f127bd4ae650a7f4f4376d0334026a95"))
                Read(s,new[]{Evil});
        if(blue || aryx) Blue=Community("nikkorap/NOBlueprinter-Releases",@"\ABlueprinter_([0-9.]+)\.dll\z");
        if(aryx) Aryx=Community("Aryx3D/AryxWeaponryPack",@"\AAryxWeaponsPack_([0-9.]+)\.dll\z");
        if(frame) Frame=Community("Talon-One-Fighter-Squadron/nuclear-option-frame-generation",
            @"\ANuclearOption-FrameGeneration-([0-9.]+)-win-x64\.zip\z",true);
    }
    public void ExtractGraphics(string dir) {
        using(var zip=new ZipArchive(new MemoryStream(graphics),ZipArchiveMode.Read)) {
            if(zip.GetEntry("Setup.cmd")==null) throw new IOException("Missing Frame Generation Setup.cmd");
            foreach(var entry in zip.Entries) {
                if(!Regex.IsMatch(entry.FullName,@"\A([\w-][\w.-]*/)*[\w-][\w.-]*\z")) throw new IOException("Unexpected graphics ZIP path");
                string path=Path.Combine(dir,entry.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var output=File.Open(path,FileMode.CreateNew))
                using(var input=entry.Open()) input.CopyTo(output);
            }
        }
    }
    public void SetupGraphics(string root,bool dlss) {
        CheckClosed();
        root=Path.GetFullPath(root);
        if(root.IndexOfAny(new[]{'%','"','!','\r','\n'})>=0) throw new IOException("Unsupported characters in game path for Setup.cmd");
        string dir=Path.Combine(Path.GetTempPath(),"NO-Graphics-"+Guid.NewGuid());
        Directory.CreateDirectory(dir);
        try {
            ExtractGraphics(dir);
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"),
                "/d /v:off /c Setup.cmd "+(dlss?"DLSS":"FSR")+" \""+root+"\""){WorkingDirectory=dir,UseShellExecute=false};
            using(var proc=Process.Start(start)) {
                proc.WaitForExit();
                if(proc.ExitCode!=0) throw new IOException("Frame Generation setup exited with code "+proc.ExitCode);
            }
        } finally { Directory.Delete(dir,true); }
    }
    public void Loader() {
        using(var s=Download("BepInEx/BepInEx","v5.4.23.6","BepInEx_win_x64_5.4.23.6.zip","sha256:6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"))
            Read(s,new[]{Core,"winhttp.dll","doorstop_config.ini",".doorstop_version"});
    }
    protected virtual void CheckClosed() {
        if(Process.GetProcessesByName("NuclearOption").Length!=0) throw new IOException("Close Nuclear Option first.");
    }
    public Func<string> Result;
    public string Install(string root,bool gpd,bool displays,bool keepPersonal=false) {
        root=Path.GetFullPath(root);
        if(!File.Exists(Path.Combine(root,"NuclearOption.exe")) || !Directory.Exists(Path.Combine(root,"NuclearOption_Data")))
            throw new IOException("Select the folder containing NuclearOption.exe and NuclearOption_Data.");
        CheckClosed();
        bool loader=File.Exists(Path.Combine(root,Core));
        if(loader) {
            if(AssemblyName.GetAssemblyName(Path.Combine(root,Core)).Version.Major!=5 ||
                !File.Exists(Path.Combine(root,"winhttp.dll"))) throw new IOException("Check existing BepInEx 5 installation.");
        } else {
            foreach(string name in new[]{"winhttp.dll","doorstop_config.ini","BepInEx/core"})
                if(File.Exists(Path.Combine(root,name)) || Directory.Exists(Path.Combine(root,name)))
                    throw new IOException(Lang.Text("Existing loader files found. Check {0} before installing.",name));
            Loader();
        }
        if((includeEvil && !Files.ContainsKey(Evil)) || Warning!="") throw new IOException("Check downloads first.");
        if(!includeEvil && (gpd || displays)) throw new IOException("These builds require CNO-EVIL.");
        string backups=Path.Combine(root,"NO-ModInstaller-backups");
        if(Directory.Exists(backups) && (File.GetAttributes(backups)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Linked backup directory: "+backups);
        string backup=Path.Combine(backups,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
        var changes = new List<string>();
        var planned=new Dictionary<string,byte[]>(Files,StringComparer.OrdinalIgnoreCase);
        if(Aryx!=null) planned[Personal[0]]=Files[Profile];
        planned.Remove(Profile);
        string plugins=Path.Combine(root,Plugins);
        var imported=Profiles.ImportedDlls(plugins);
        if(Directory.Exists(plugins)) foreach(string file in Directory.GetFiles(plugins,"*.dll")) {
            string leaf=Path.GetFileName(file);
            if((Blue!=null && Regex.IsMatch(leaf,@"^Blueprinter(_[0-9.]+)?\.dll$",RegexOptions.IgnoreCase)) ||
               (Aryx!=null && Regex.IsMatch(leaf,@"^AryxWeaponsPack(_[0-9.]+)?\.dll$",RegexOptions.IgnoreCase)))
                if(!planned.ContainsKey(Plugins+leaf)) planned.Add(Plugins+leaf,null);
        }
        foreach(var pair in planned) {
            string name=pair.Key;
            if(!name.StartsWith(Plugins) && loader) continue;
            if(name==Personal[0] && !gpd || name.StartsWith(Plugins+"CNO-Extensions/") && !displays) continue;
            if(keepPersonal && ((name==Personal[0] && File.Exists(Path.Combine(root,name))) ||
                (name.StartsWith(Plugins+"CNO-Extensions/") && File.Exists(Path.Combine(root,Personal[1]))))) continue;
            if(pair.Value!=null && name.StartsWith(Plugins) && imported.Contains(Profiles.PluginKey(Path.GetFileName(name))))
                throw new IOException(Lang.Text("Disable the imported copy of {0} before installing the built-in version.",Path.GetFileName(name)));
            string target=Path.Combine(root,name);
            for(var d=new DirectoryInfo(Path.GetDirectoryName(target));d!=null;d=d.Parent)
                if(d.Exists && (d.Attributes&FileAttributes.ReparsePoint)!=0) throw new IOException("Linked directory: "+d.FullName);
            if(File.Exists(target)) {
                if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0) throw new IOException("Linked file: "+target);
                if(pair.Value!=null && Hash(File.ReadAllBytes(target))==Hash(pair.Value)) continue;
                string copy=Path.Combine(backup,name+".bak");
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.Copy(target,copy);
            }
            changes.Add(name);
        }
        CheckClosed();
        var done=new Stack<string>();
        try {
            foreach(string name in changes) {
                string target=Path.Combine(root,name);
                if(planned[name]==null) { File.Delete(target); done.Push(name); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                string temp=target+"."+Guid.NewGuid()+".tmp";
                try {
                    File.WriteAllBytes(temp,planned[name]);
                    if(File.Exists(Path.Combine(backup,name+".bak"))) File.Replace(temp,target,null);
                    else File.Move(temp,target);
                    done.Push(name);
                } finally { File.Delete(temp); }
            }
        } catch(Exception error) {
            bool failed=false;
            foreach(string name in done) {
                try {
                    string copy=Path.Combine(backup,name+".bak"), target=Path.Combine(root,name);
                    if(File.Exists(copy)) File.Copy(copy,target,true); else File.Delete(target);
                } catch { failed=true; }
            }
            if(failed) throw new IOException("Rollback incomplete. Check "+backup,error);
            throw;
        }
        int count=changes.Count;
        bool saved=Directory.Exists(backup);
        Result=()=>count==0?Lang.Text("Selected files are up to date."):Lang.Text("Updated {0} files.",count)+
            Lang.Text(saved?" Originals saved in NO-ModInstaller-backups.":" Ready to launch.");
        return Result();
    }
}

partial class Launcher : Form {
    Profiles profiles;
    ComboBox packs=new DarkList();
    TextBox newName=new TextBox{MaxLength=48};
    Label active=new Label{AutoEllipsis=true};
    CheckBox evil=new Toggle();
    bool loading;
    FolderPath folder=new FolderPath();
    CheckBox gpd=new Toggle(), displays=new Toggle();
    CheckBox aryx=new Toggle(),blue=new Toggle();
    readonly ModGrid localMods=new ModGrid();
    readonly Label modTitle=new Label{BackColor=Theme.Card,ForeColor=Theme.White,Font=new Font("Segoe UI Semibold",14)};
    readonly Dictionary<string,CheckBox> managed=new Dictionary<string,CheckBox>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string,Profiles.LocalMod> inventory=new Dictionary<string,Profiles.LocalMod>();
    ComboBox graphics=new DarkList();
    const string Settings=@"HKEY_CURRENT_USER\Software\dunlun\NO-ModInstaller";
    MessageLabel status=new MessageLabel(), versions=new MessageLabel();
    ComboBox language=new DarkList{Name="language",AccessibleName="Language / Язык"};
    static readonly string[] modes={"Skip graphics setup","FSR only","DLSS + FSR (downloads NVIDIA files)"};
    readonly bool saveLanguage;
    Button install=new Button();
    Pack pack;
    bool busy;
    static string Detect() {
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
        if(String.IsNullOrEmpty(steam)) return "";
        var roots=new List<string>{steam};
        try {
            foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(steam,@"steamapps\libraryfolders.vdf")),"\"path\"\\s*\"([^\"]+)\""))
                roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        } catch(IOException) {}
        foreach(var root in roots) {
            string candidate=Path.Combine(root,@"steamapps\common\Nuclear Option");
            if(File.Exists(Path.Combine(candidate,"NuclearOption.exe"))) return Path.GetFullPath(candidate);
        }
        return "";
    }
    void Add(Control c,string text) {
        if(text!="" && !(c is TextBox) && c!=folder && c!=aryx && c!=blue) c.Tag=text;
        c.Text=text; Controls.Add(c);
    }
    void Translate() {
        bool previous=loading;
        loading=true;
        try {
            Lang.Russian=language.SelectedIndex==1;
            foreach(Control c in Controls) if(c.Tag is string) c.Text=Lang.Text((string)c.Tag);
            UpdateScreenButton();
            int mode=graphics.SelectedIndex, index=packs.SelectedIndex;
            graphics.Items.Clear();
            foreach(var item in modes) graphics.Items.Add(Lang.Text(item));
            graphics.SelectedIndex=mode;
            if(profiles!=null) {
                var names=new object[packs.Items.Count];
                packs.Items.CopyTo(names,0);
                packs.Items.Clear();
                packs.Items.AddRange(names);
                packs.SelectedIndex=index;
                active.Text=Lang.Profile(profiles.Active);
            } else active.Text=Lang.Text("Select game folder");
            RenderMods();
            status.Translate(); versions.Translate();
        } finally { loading=previous; }
    }
    ModernButton ActionButton(string text,EventHandler click,string glyph="",bool card=true) {
        var b=new ModernButton{Glyph=glyph,BackColor=card?Theme.Card:Theme.Bg};
        b.Click+=click; Add(b,text); return b;
    }
    Label Caption(float size,Color color,bool bold=false) {
        return new Label{BackColor=Theme.Card,ForeColor=color,Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size)};
    }
    static void ClosedGame() {
        if(Process.GetProcessesByName("NuclearOption").Length!=0) throw new IOException("Close Nuclear Option before changing modpacks.");
    }
    int Choices() {
        return (gpd.Checked?1:0)|(displays.Checked?2:0)|(aryx.Checked?8:0)|
            (blue.Checked?16:0)|(graphics.SelectedIndex<<5)|(evil.Checked?0:128);
    }
    void LoadProfiles() {
        loading=true;
        try {
            profiles=null; packs.Items.Clear(); active.Text=Lang.Text("Select game folder");
            inventory.Clear();
            RenderMods();
            profiles=new Profiles(folder.Text,ClosedGame);
            packs.Items.AddRange(profiles.DisplayNames().ToArray());
            packs.SelectedItem=profiles.Active;
            active.Text=Lang.Profile(profiles.Active);
            int prefs=profiles.Selection(Registry.GetValue(Settings,"Selection",3) as int? ?? 3);
            evil.Checked=(prefs&128)==0;
            gpd.Checked=(prefs&1)!=0; displays.Checked=(prefs&2)!=0;
            aryx.Checked=(prefs&8)!=0;
            blue.Checked=aryx.Checked || (prefs&16)!=0; blue.Enabled=!aryx.Checked;
            graphics.SelectedIndex=Math.Min(2,(prefs>>5)&3);
            RefreshLocalMods(true);
        } finally { loading=false; }
    }
    void RefreshLocalMods(bool reset=false) {
        inventory=profiles.Inventory();
        bool previous=loading;
        loading=true;
        try {
            foreach(var pair in managed) {
                Profiles.LocalMod mod;
                if(inventory.TryGetValue(pair.Key,out mod) && (reset || profiles.IsOn(mod)))
                    pair.Value.Checked=profiles.IsOn(mod);
            }
            if(aryx.Checked) blue.Checked=true;
            blue.Enabled=!aryx.Checked;
            RenderMods();
            Dependencies();
        } finally {loading=previous;}
    }
    void RenderMods() {
        displays.Text=Lang.Text("CNO-Extensions   /   Test");
        localMods.Populate(profiles,inventory,managed);
        modTitle.Text=Lang.Text("Mod selection")+"  ·  "+localMods.Count;
    }
    async void ToggleLocal(CheckBox toggle,Profiles.LocalMod mod) {
        if(busy || profiles==null) return;
        bool on=!profiles.IsOn(mod);
        if(!on && toggle==evil && (gpd.Checked || displays.Checked)) {
            status.Set("Disable NO-GPD and CNO-Extensions first."); return;
        }
        bool builtin=managed.ContainsValue(toggle);
        busy=true; Enabled=false;
        try {
            Profiles.LocalMod dependency=null;
            if(toggle==aryx) inventory.TryGetValue("Blueprinter",out dependency);
            await Task.Run(()=>{
                if(on) profiles.EnableWithDependency(mod,dependency);
                else profiles.SetMod(mod,false);
            });
            loading=true;
            toggle.Checked=on;
            RefreshLocalMods(true);
            status.Set(()=>Lang.Text(on?"Enabled: {0}":"Disabled: {0}",mod.Name));
        } catch(Exception e) {status.Error(e.Message);return;}
        finally {loading=false; busy=false; Enabled=true;}
        if(builtin) await Run(false);
    }
    void Dependencies() {
        if(!evil.Checked) {
            if(gpd.AutoCheck) gpd.Checked=false;
            if(displays.AutoCheck) displays.Checked=false;
        }
        gpd.Enabled=evil.Checked || gpd.Checked;
        displays.Enabled=evil.Checked || displays.Checked;
    }
    async Task Activate(bool create,bool clone) {
        try {
            if(profiles==null) throw new IOException("Browse to your game folder first.");
            string target=create?newName.Text.Trim():(string)packs.SelectedItem;
            if(!create && target==profiles.Active) return;
            ClosedGame();
            if(create && target.Length==0) {status.Set("Enter a new modpack name."); newName.Focus(); return;}
            if(!create && MessageBox.Show(Lang.Text("Keep the current pack and activate {0}?",Lang.Profile(target)),Text,MessageBoxButtons.OKCancel)!=DialogResult.OK) return;
            int prefs=Choices();
            var library=profiles;
            Enabled=false; busy=true;
            status.Set(()=>Lang.Text("Saving {0} and switching packs...",Lang.Profile(profiles.Active)));
            try {
                await Task.Run(()=>{
                    library.Save(prefs);
                    if(create) library.Create(target,clone,prefs);
                    library.Switch(target);
                });
            } finally { Enabled=true; busy=false; }
            newName.Clear(); LoadProfiles();
            await Run(false);
        } catch(Exception e) {
            try {
                var previous=profiles;
                var current=new Profiles(folder.Text,ClosedGame);
                if(previous==null || Lang.Profile(current.Active)!=active.Text) {LoadProfiles(); pack=null; install.Enabled=false;}
            } catch { profiles=null; install.Enabled=false; }
            status.Error(e.Message);
        }
    }
    async void ManagePacks(object sender,EventArgs args) {
        try {
            if(profiles==null) throw new IOException("Select the game folder first.");
            using(var manager=new PackManager(profiles,Choices())) {
                manager.ShowDialog(this);
                if(!manager.Changed) return;
                if(manager.Switched) {
                    LoadProfiles();
                    await Run(false);
                } else {
                    packs.Items.Clear();
                    packs.Items.AddRange(profiles.DisplayNames().ToArray());
                    packs.SelectedItem=profiles.Active;
                    active.Text=Lang.Profile(profiles.Active);
                    RefreshLocalMods();
                }
            }
        } catch(Exception e) {status.Error(e.Message);}
    }
    async void LocalFiles(bool add,string[] dropped=null) {
        try {
            if(profiles==null) throw new IOException("Select the game folder first.");
            if(!add) {
                ClosedGame();
                Directory.CreateDirectory(profiles.Plugins);
                Process.Start("explorer.exe","\""+profiles.Plugins+"\"");
                return;
            }
            if(dropped==null) using(var picker=new OpenFileDialog{Multiselect=true,Filter="BepInEx (*.dll, *.zip)|*.dll;*.zip"}) {
                if(picker.ShowDialog(this)!=DialogResult.OK) return;
                dropped=picker.FileNames;
            }
            busy=true; Enabled=false;
            var errors=new List<string>();
            int count=0;
            foreach(string path in dropped) {
                try {await Task.Run(()=>profiles.Import(path)); count++;}
                catch(Exception e) {errors.Add(Path.GetFileName(path)+": "+Lang.Error(e.Message));}
            }
            RefreshLocalMods();
            status.Set(()=>Lang.Text("Imported: {0}. Turn on a mod to enable it for this pack.",count));
            if(errors.Count>0) MessageBox.Show(this,String.Join(Environment.NewLine,errors),Text);
        } catch(Exception e) {status.Error(e.Message);}
        finally {busy=false; Enabled=true;}
    }
    public Launcher(bool persistLanguage=true) {
        saveLanguage=persistLanguage;
        Text="NO-ModInstaller"; StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.Sizable; MaximizeBox=true;
        Font=new Font("Segoe UI",10);
        MinimumSize=SizeFromClientSize(new Size(800,564));
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        var preferred=SizeFromClientSize(new Size(1020,668));
        Size=new Size(Math.Min(area.Width,preferred.Width),Math.Min(area.Height,preferred.Height));
        DoubleBuffered=true; ResizeRedraw=true; Theme.Window(this);
        Add(titleLabel=new Label{Font=new Font("Segoe UI",17,FontStyle.Bold)},Text);
        Add(subtitle=new Label{ForeColor=Theme.Muted,Font=new Font("Segoe UI Semibold",8)},"NUCLEAR OPTION    /    WINDOWS  x64");
        screenButton=ActionButton("",delegate {ToggleFullScreen();},"expand",false);
        screenButton.Name="fullScreen";
        helpButton=ActionButton("Quick guide",delegate {
            using(var help=new QuickGuide(false)) help.ShowDialog(this);
        },"guide",false);
        Add(language,"");
        language.Items.AddRange(new[]{"ENG","RUS"});
        language.SelectedIndex=Lang.Russian?1:0;
        language.SelectedIndexChanged+=delegate {
            Translate();
            if(saveLanguage) try {Registry.SetValue(Settings,"Language",language.SelectedItem);}
                catch(Exception e) {status.Error(e.Message);}
        };
        folder.BackColor=Theme.Card; folder.ForeColor=Theme.White;
        Add(folderLabel=Caption(9,Theme.Muted,true),"GAME FOLDER");
        Add(folder,Detect());
        browseButton=ActionButton("Browse",async delegate {
            using(var dialog=new FolderBrowserDialog{SelectedPath=folder.Text,ShowNewFolderButton=false,Description=Lang.Text("Select the Nuclear Option game folder.")})
                if(dialog.ShowDialog()==DialogResult.OK) {
                    folder.Text=dialog.SelectedPath;
                    try { LoadProfiles(); await Run(false); }
                    catch(Exception e) {status.Error(e.Message); install.Enabled=false;}
                }
        });
        Add(activeLabel=Caption(9,Theme.Mint,true),"ACTIVE MODPACK");
        active.Name="activeProfile"; active.Font=new Font("Segoe UI Semibold",14); active.BackColor=Theme.Card;
        Add(active,"");
        Add(packs,"");
        packs.FormattingEnabled=true;
        packs.Format+=delegate(object sender,ListControlConvertEventArgs e) {e.Value=Lang.Profile((string)e.ListItem);};
        switchButton=ActionButton("Switch modpack",async delegate { await Activate(false,false); },"switch");
        switchButton.Fill=Theme.Tint;
        Add(nameLabel=Caption(9,Theme.Muted,true),"NEW MODPACK NAME");
        newName.BackColor=Theme.Field; newName.ForeColor=Theme.White; newName.BorderStyle=BorderStyle.None;
        newName.Enter+=delegate {Invalidate();}; newName.Leave+=delegate {Invalidate();};
        Add(newName,"");
        emptyButton=ActionButton("Start empty",async delegate { await Activate(true,false); },"add");
        cloneButton=ActionButton("Clone active",async delegate { await Activate(true,true); },"copy");
        manageButton=ActionButton("Manage modpacks",ManagePacks,"packs");
        manageButton.Name="managePacks";
        AllowDrop=true;
        DragEnter+=delegate(object sender,DragEventArgs e) {
            if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy;
        };
        DragDrop+=delegate(object sender,DragEventArgs e) {
            if(!busy) LocalFiles(true,(string[])e.Data.GetData(DataFormats.FileDrop));
        };
        pluginsButton=ActionButton("Open active plugins",delegate {LocalFiles(false);},"folder");
        Add(trustNote=Caption(9,Theme.Muted),"Only add mods you trust.");
        Add(modTitle,"");
        versions.ForeColor=Theme.Muted; versions.BackColor=Theme.Card; versions.Font=new Font("Segoe UI",9);
        Add(versions,"");
        updatesButton=ActionButton("Check updates",async delegate {
            if(profiles==null) return;
            try {RefreshLocalMods(); Pack.ResetChecks(); await Run(false);}
            catch(Exception e) {status.Error(e.Message);}
        },"refresh");
        addMods=ActionButton("Add mods",delegate {LocalFiles(true);},"add");
        addMods.Fill=Theme.Mint;
        managed.Add("CNO-EVIL",evil); managed.Add("Aryx Weapons Pack",aryx);
        managed.Add("NO-GPD",gpd); managed.Add("Blueprinter",blue); managed.Add("CNO-Extensions",displays);
        foreach(var pair in managed) {
            string key=pair.Key;
            var toggle=pair.Value;
            toggle.Text=key; toggle.AccessibleName=key;
            toggle.Click+=delegate {
                Profiles.LocalMod mod;
                if(!toggle.AutoCheck && inventory.TryGetValue(key,out mod)) ToggleLocal(toggle,mod);
            };
        }
        evil.Text="CNO-EVIL   /   1.1.9";
        localMods.Switch+=ToggleLocal;
        Add(localMods,"");
        Add(graphicsLabel=Caption(10.5f,Theme.White,true),"Graphics setup");
        Add(graphics,"");
        Add(installNote=Caption(9.5f,Theme.Muted),"Local mods switch immediately. Use Install selected for downloads.");
        status.TextAlign=ContentAlignment.MiddleLeft; status.ForeColor=Theme.Muted;status.Font=new Font("Segoe UI",9.5f);
        Add(status,"");
        install=ActionButton("Install selected",async delegate { await Run(true); },"install",false);
        ((ModernButton)install).Fill=Theme.Mint;
        playButton=ActionButton("Play via Steam",delegate {
            try { Process.Start("steam://run/2168680"); } catch(Exception e) { status.Error(e.Message); }
        },"play",false);
        evil.CheckedChanged+=async delegate {
            if(loading) return;
            loading=true; Dependencies(); loading=false;
            await Run(false);
        };
        aryx.CheckedChanged+=async delegate {
            if(loading) return;
            blue.Enabled=!aryx.Checked;
            if(aryx.Checked && !blue.Checked) blue.Checked=true;
            else await Run(false);
        };
        blue.CheckedChanged+=async delegate { await Run(false); };
        graphics.SelectedIndexChanged+=async delegate { await Run(false); };
        install.Enabled=false;
        layoutReady=true;
        ArrangeWindow();
        Translate();
        Shown+=async delegate {
            try {LoadProfiles(); await Run(false);}
            catch(Exception e) { status.Error(e.Message); }
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
    }
    async Task Run(bool apply) {
        if(busy || loading || profiles==null) return;
        int mode=graphics.SelectedIndex;
        bool weapons=aryx.Checked,prints=blue.Checked;
        bool cno=evil.Checked;
        if(apply && MessageBox.Show(Lang.Text("Update {0} with BepInEx 5 if missing and selected mods? Previous matching DLLs will be backed up and replaced.",Lang.Profile(profiles.Active))+
            (profiles.Active==Profiles.Original?"\n\n"+Lang.Text("This changes your original setup. Cancel and choose Clone active to keep it intact."):"")+
            (mode>0?"\n\n"+Lang.Text("Then run Talon-One-Fighter-Squadron's Setup.cmd for {0}? Graphics setup manages its own files separately.",graphics.Text):""),
            Text,MessageBoxButtons.OKCancel)!=DialogResult.OK) return;
        bool points=gpd.Checked, screens=displays.Checked;
        string path=folder.Text.Trim();
        busy=true; Enabled=false;
        try {
            if(apply) {
                status.Set("Checking files and installing...");
                await Task.Run(()=>pack.Install(path,points,screens,pack.Bundled || String.IsNullOrEmpty(pack.Repo)));
                status.Set(pack.Result);
                profiles.Save(Choices());
                if(mode>0) {
                    status.Set("Core mods installed. Running Frame Generation setup...");
                    try {
                        await Task.Run(()=>pack.SetupGraphics(path,mode==2));
                        status.Set("Installed. Choose DirectX 12 for DLSS or Vulkan for FSR in Steam launch options.");
                    } catch(Exception e) {
                        string error=e.Message;
                        status.Set(()=>Lang.Text("Core mods installed. Graphics setup failed: ")+Lang.Error(error));
                    }
                }
                RefreshLocalMods();
            } else {
                pack=null; versions.Set("Checking GitHub releases...");
                status.Set("Downloading and verifying packages...");
                var next=await Task.Run(()=>{var p=new Pack(); p.Refresh(weapons,prints,mode>0,cno); return p;});
                versions.Set(()=>Lang.Text("Pack")+" "+next.Version+"  /  BepInEx 5  /  "+(cno?"CNO-EVIL "+next.EvilVersion:Lang.Text("Custom selection")));
                if(next.Warning!="") status.Error(next.Warning);
                else {
                    pack=next;
                    aryx.Text="Aryx Weapons Pack  "+pack.Aryx;
                    blue.Text="Blueprinter  "+pack.Blue;
                    string message=!cno?"Add local plugins or install selected mods. Install also sets up BepInEx if missing.":pack.Bundled || String.IsNullOrEmpty(pack.Repo)?"Using bundled personal mods. No public pack release found.":"Packages verified. Select Install to apply.";
                    string frame=pack.Frame;
                    status.Set(()=>Lang.Text(message)+(mode>0?"\n"+Lang.Text("Frame Generation {0} ready for setup.",frame):""));
                }
            }
        } catch(Exception e) {status.Error(e.Message); if(!apply) versions.Set("Download unavailable");}
        finally { busy=false; Enabled=true; install.Enabled=pack!=null; }
    }
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Lang.Russian=(Registry.GetValue(Settings,"Language","ENG") as string)=="RUS";
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\dunlun.NO-ModInstaller",out first)) {
            if(!first) { MessageBox.Show(Lang.Text("NO-ModInstaller is already open.")); return; }
            if((Registry.GetValue(Settings,"QuickGuideSeen",0) as int? ?? 0)!=1) {
                using(var welcome=new QuickGuide(true)) {
                    if(welcome.ShowDialog()!=DialogResult.OK) return;
                    Lang.Russian=welcome.Russian;
                }
                try {
                    Registry.SetValue(Settings,"Language",Lang.Russian?"RUS":"ENG");
                    Registry.SetValue(Settings,"QuickGuideSeen",1);
                } catch(Exception e) { MessageBox.Show(e.Message,"NO-ModInstaller"); }
            }
            Application.Run(new Launcher());
        }
    }
}
