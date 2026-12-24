using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Profiles {
    public sealed class LocalMod {
        public readonly Guid Id;
        public readonly string Name;
        public LocalMod(Guid id,string name) { Id=id; Name=name; }
        public string Folder {get{return "NO-Local-"+Id.ToString("N");}}
    }
    string Catalog {
        get {
            Safe(library);
            string path=Path.Combine(library,".mods");
            Safe(path); return path;
        }
    }
    public List<LocalMod> Mods() {
        var result=new List<LocalMod>();
        if(!Directory.Exists(Catalog)) return result;
        foreach(string path in Directory.GetDirectories(Catalog)) {
            Guid id;
            if(!Guid.TryParseExact(Path.GetFileName(path),"N",out id)) continue;
            Safe(path);
            string label=Path.Combine(path,"name.txt");
            Safe(label);
            result.Add(new LocalMod(id,File.ReadAllText(label)));
        }
        result.Sort((a,b)=>StringComparer.CurrentCultureIgnoreCase.Compare(a.Name,b.Name));
        return result;
    }
    static void Unpack(string file,string payload) {
        using(var input=File.OpenRead(file))
        using(var zip=new ZipArchive(input,ZipArchiveMode.Read)) {
            if(zip.Entries.Count>2048) throw new IOException("Mod archive is too large.");
            const string prefix="BepInEx/plugins/";
            bool wrapped=false,hasDll=false;
            long remaining=512L*1024*1024;
            foreach(var entry in zip.Entries)
                if(entry.FullName.Replace('\\','/').StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) wrapped=true;
            byte[] buffer=new byte[65536];
            foreach(var entry in zip.Entries) {
                string path=entry.FullName.Replace('\\','/');
                if(path.EndsWith("/")) continue;
                foreach(string part in path.Split('/')) {
                    if(part.Length==0 || part.EndsWith(".") || part.Trim()!=part ||
                       part.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                       Regex.IsMatch(part,@"^(CON|AUX|PRN|NUL|COM[0-9]|LPT[0-9])(\.|$)",RegexOptions.IgnoreCase))
                        throw new IOException("Invalid ZIP path.");
                }
                if(wrapped) {
                    if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) continue;
                    path=path.Substring(prefix.Length);
                } else if(path.StartsWith("BepInEx/",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Choose a plugin-only archive.");
                if(Regex.IsMatch(path,@"\.(cmd|exe|bat|ps1|lnk|vbs|msi|scr|com|hta)$",RegexOptions.IgnoreCase))
                    throw new IOException("Choose a plugin-only archive.");
                if(path.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)) hasDll=true;
                string dest=Path.GetFullPath(Path.Combine(payload,path));
                if(!dest.StartsWith(Path.GetFullPath(payload)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Invalid ZIP path.");
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                using(var source=entry.Open())
                using(var output=File.Open(dest,FileMode.CreateNew)) {
                    int count;
                    while((count=source.Read(buffer,0,buffer.Length))>0) {
                        remaining-=count;
                        if(remaining<0) throw new IOException("Mod archive is too large.");
                        output.Write(buffer,0,count);
                    }
                }
            }
            if(!hasDll) throw new IOException("No plugin DLL found in the ZIP.");
        }
    }
    public LocalMod Import(string file) {
        string ext=Path.GetExtension(file).ToLowerInvariant();
        if(ext!=".dll" && ext!=".zip") throw new IOException("Select a DLL or ZIP file.");
        string name=Path.GetFileNameWithoutExtension(file);
        if(String.IsNullOrWhiteSpace(name)) throw new IOException("Select a DLL or ZIP file.");
        if(Mods().Exists(m=>String.Equals(m.Name,name,StringComparison.OrdinalIgnoreCase)))
            throw new IOException("Already in My mods. Use a distinct file name for another version.");
        var mod=new LocalMod(Guid.NewGuid(),name);
        string temp=Path.Combine(Catalog,".import-"+mod.Id);
        string payload=Path.Combine(temp,"files");
        Directory.CreateDirectory(payload);
        try {
            if(ext==".zip") Unpack(file,payload);
            else File.Copy(file,Path.Combine(payload,Path.GetFileName(file)));
            File.WriteAllText(Path.Combine(temp,"name.txt"),name);
            Directory.Move(temp,Path.Combine(Catalog,mod.Id.ToString("N")));
            return mod;
        } finally { if(Directory.Exists(temp)) Directory.Delete(temp,true); }
    }
    static void DllNames(string dir,HashSet<string> files,bool check) {
        Safe(dir);
        foreach(string file in Directory.GetFiles(dir,"*.dll")) {
            string name=Path.GetFileName(file);
            if(check && files.Contains(PluginKey(name))) throw new IOException(Lang.Text("Already installed: {0}",name));
            if(!check) files.Add(PluginKey(name));
        }
        foreach(string sub in Directory.GetDirectories(dir)) DllNames(sub,files,check);
    }
    public static string PluginKey(string name) {
        return Regex.Replace(name,@"^(AryxWeaponsPack|Blueprinter)_[0-9.]+\.dll$","$1.dll",RegexOptions.IgnoreCase);
    }
    public static HashSet<string> ImportedDlls(string plugins) {
        var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Safe(plugins);
        if(Directory.Exists(plugins))
            foreach(var dir in Directory.GetDirectories(plugins,"NO-Local-*")) DllNames(dir,files,false);
        return files;
    }
    public bool IsOn(LocalMod mod) {return Directory.Exists(Path.Combine(Plugins,mod.Folder));}
    public void SetMod(LocalMod mod,bool on) {
        checkClosed(); Safe(live); Safe(Plugins);
        if(on==IsOn(mod)) return;
        string dest=Path.Combine(Plugins,mod.Folder);
        string slot=Directory.CreateDirectory(Slot(Active)).FullName;
        string parked=Path.Combine(slot,mod.Folder);
        Safe(dest); Safe(parked);
        // A disabled copy stays with its profile, including any plugin-created files.
        if(!on) {Directory.Move(dest,parked);return;}
        string source=Path.Combine(Catalog,mod.Id.ToString("N"));
        Safe(source);
        bool restore=Directory.Exists(parked);
        string from=restore?parked:Path.Combine(source,"files");
        Directory.CreateDirectory(Plugins);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        DllNames(Plugins,names,false);
        DllNames(from,names,true);
        if(restore) {Directory.Move(parked,dest);return;}
        string temp=Path.Combine(slot,".enable-"+Guid.NewGuid());
        try {
            CopyTree(from,temp);
            checkClosed();
            Directory.Move(temp,dest);
        } finally {if(Directory.Exists(temp)) Directory.Delete(temp,true);}
    }
}

// Both views use the same row layout and per-profile switch behavior.
sealed class ModGrid : Panel {
    const int Row=32;
    readonly ToolTip tips=new ToolTip();
    public event Action<bool> Working;
    public event Action<string> Feedback;
    public int Count {get;private set;}
    public ModGrid() {
        BackColor=Theme.Card;
        AutoScroll=true;
        DoubleBuffered=true;
        Name="localMods";
    }
    protected override void Dispose(bool disposing) {
        if(disposing) tips.Dispose();
        base.Dispose(disposing);
    }
    public void Populate(Profiles profiles,string empty) {
        SuspendLayout();
        try {
            tips.RemoveAll();
            AutoScrollPosition=Point.Empty;
            while(Controls.Count>0) Controls[0].Dispose();
            Count=0;
            int width=(Width-SystemInformation.VerticalScrollBarWidth-12)/2;
            if(profiles!=null) foreach(var mod in profiles.Mods()) {
                var toggle=new Toggle{Text=mod.Name,Checked=profiles.IsOn(mod),AutoCheck=false,AccessibleName=mod.Name};
                toggle.SetBounds(Count%2*(width+12),Count/2*Row,width,Row);
                tips.SetToolTip(toggle,mod.Name);
                toggle.Click+=async delegate {
                    bool on=!toggle.Checked;
                    Working(true);
                    try {
                        await Task.Run(()=>profiles.SetMod(mod,on));
                        toggle.Checked=profiles.IsOn(mod);
                        Feedback(Lang.Text(on?"Enabled: {0}":"Disabled: {0}",mod.Name));
                    } catch(Exception e) {Feedback(Lang.Error(e.Message));}
                    finally {Working(false);}
                };
                Controls.Add(toggle);
                Count++;
            }
            if(Count==0) Controls.Add(new Label{Text=empty,ForeColor=Theme.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});
        } finally {ResumeLayout(true);}
    }
}

sealed class ModLibrary : Form {
    readonly Profiles profiles;
    readonly ModGrid list=new ModGrid();
    readonly Label message=new Label{ForeColor=Theme.Muted};
    readonly ModernButton add=new ModernButton{Glyph="add",Fill=Theme.Mint};
    bool busy;
    public ModLibrary(Profiles current,string[] dropped=null) {
        profiles=current;
        Text="NO-ModInstaller  /  "+Lang.Text("My mods");
        Theme.Window(this);
        Font=new Font("Segoe UI",10); ClientSize=new Size(650,485);
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;
        Place(new Label{Text=Lang.Text("My mods"),Font=new Font("Segoe UI Semibold",18)},22,14,380,39);
        Place(new Label{Text=Lang.Text("Active pack: {0}",Lang.Profile(profiles.Active)),AutoEllipsis=true,ForeColor=Theme.Mint},24,56,410,26);
        add.Text=Lang.Text("Add mods");
        Place(add,445,23,180,44);
        add.Click+=async delegate {
            using(var picker=new OpenFileDialog{Multiselect=true,Filter="BepInEx (*.dll, *.zip)|*.dll;*.zip"}) {
                if(picker.ShowDialog(this)==DialogResult.OK) await ImportFiles(picker.FileNames);
            }
        };
        list.Working+=Busy;
        list.Feedback+=delegate(string text){message.Text=text;};
        Place(list,24,95,602,256);
        Place(message,24,377,600,94);
        AllowDrop=true;
        DragEnter+=delegate(object sender,DragEventArgs e) {
            if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy;
        };
        DragDrop+=async delegate(object sender,DragEventArgs e) {
            if(!busy) await ImportFiles((string[])e.Data.GetData(DataFormats.FileDrop));
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
        Shown+=async delegate {if(dropped!=null) await ImportFiles(dropped);};
        ShowMods();
    }
    void Place(Control c,int x,int y,int w,int h) {c.SetBounds(x,y,w,h); Controls.Add(c);}
    void ShowMods() {
        list.Populate(profiles,Lang.Text("Drop DLL or ZIP files here, or click Add mods."));
        message.Text=Lang.Text("Only import trusted plugins. Switches apply immediately to this pack. Close the game before switching. Install BepInEx from the main window if needed.");
    }
    void Busy(bool state) {
        busy=state; list.Enabled=add.Enabled=!state; UseWaitCursor=state;
    }
    async Task ImportFiles(string[] paths) {
        Busy(true);
        try {
            int count=0;
            var errors=new List<string>();
            foreach(string path in paths) {
                try {await Task.Run(()=>profiles.Import(path)); count++;}
                catch(Exception e) {errors.Add(Path.GetFileName(path)+": "+Lang.Error(e.Message));}
            }
            ShowMods();
            message.Text=Lang.Text("Imported: {0}. Turn on a mod to enable it for this pack.",count);
            if(errors.Count>0) MessageBox.Show(this,String.Join(Environment.NewLine,errors),Text);
        } catch(Exception e) {message.Text=Lang.Error(e.Message);}
        finally {Busy(false);}
    }
}
