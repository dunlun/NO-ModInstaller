using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Profiles {
    public class LocalMod {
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
            throw new IOException("Already imported. Use a distinct file name for another version.");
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
    public bool IsOn(LocalMod mod) {
        var disk=mod as DiskMod;
        if(disk==null) return Directory.Exists(Path.Combine(Plugins,mod.Folder));
        string path=Path.Combine(Plugins,disk.Leaf);
        return disk.DirectoryEntry?Directory.Exists(path):File.Exists(path);
    }
    public void SetMod(LocalMod mod,bool on) {
        checkClosed(); Safe(live); Safe(Plugins);
        if(on==IsOn(mod)) return;
        if(mod is DiskMod) {SetDisk((DiskMod)mod,on);return;}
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

// Only packages already available on this PC belong in the main grid.
sealed class ModGrid : Panel {
    const int Row=32;
    bool arranging;
    public int Columns {get;private set;}
    readonly ToolTip tips=new ToolTip();
    public event Action<CheckBox,Profiles.LocalMod> Switch;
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
    protected override void OnSizeChanged(EventArgs e) {
        base.OnSizeChanged(e);
        Reflow();
    }
    void Reflow() {
        if(arranging || Width<=0 || Height<=0) return;
        arranging=true;
        int first=(-AutoScrollPosition.Y/Row)*Math.Max(1,Columns);
        SuspendLayout();
        try {
            AutoScrollPosition=Point.Empty;
            int space=Width-SystemInformation.VerticalScrollBarWidth-6;
            Columns=Math.Max(1,(space+12)/270);
            int step=(space+12)/Columns;
            for(int i=0;i<Controls.Count;i++)
                Controls[i].SetBounds(i%Columns*step,i/Columns*Row,Math.Max(1,step-12),Row);
        } finally {
            ResumeLayout(true);
            PerformLayout();
            AutoScrollPosition=new Point(0,(first/Columns)*Row);
            arranging=false;
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if(Count!=0) return;
        TextRenderer.DrawText(e.Graphics,Lang.Text("No local mods yet. Use Add mods or preview a pack in Manage modpacks."),
            Font,ClientRectangle,Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
    }
    public void Populate(Profiles profiles,Dictionary<string,Profiles.LocalMod> inventory,Pack pack) {
        int scroll=-AutoScrollPosition.Y;
        SuspendLayout();
        try {
            tips.RemoveAll();
            AutoScrollPosition=Point.Empty;
            while(Controls.Count>0) Controls[0].Dispose();
            Count=0;
            var names=new SortedSet<string>(inventory.Keys,StringComparer.OrdinalIgnoreCase);
            foreach(string name in names) {
                Profiles.LocalMod mod;
                inventory.TryGetValue(name,out mod);
                string text=name;
                Pack.Row row;
                if(pack!=null && pack.Rows.TryGetValue(name,out row) && row.Installed!=null)
                    text+="  "+row.Installed+(pack.CheckedOnline && row.Update?"  ↑":"");
                var toggle=new Toggle{Text=text,Checked=profiles.IsOn(mod),AutoCheck=false,AccessibleName=name};
                toggle.Click+=delegate {Switch(toggle,mod);};
                var disk=mod as Profiles.DiskMod;
                tips.SetToolTip(toggle,disk==null?name:disk.Leaf+"  /  "+Lang.Profile(disk.PackName));
                Controls.Add(toggle);
                Count++;
            }
            Reflow();
        } finally {ResumeLayout(true);}
        AutoScrollPosition=new Point(0,scroll);
        Invalidate();
    }
}
