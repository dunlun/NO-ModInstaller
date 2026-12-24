using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

// The active pack lives in BepInEx. Inactive trees are outside the loader's search path.
partial class Profiles {
    public const string Original="My original setup";
    static readonly string[] Trees={"plugins","config","patchers","cache","Blueprinter_Cache"};
    readonly string live,library,marker,journal;
    readonly Action checkClosed;
    public string Active {get;private set;}
    public string Plugins {get{return Path.Combine(live,"plugins");}}
    public bool LoaderReady {
        get {
            string core=Path.Combine(live,"core","BepInEx.dll");
            if(!File.Exists(core) || !File.Exists(Path.Combine(Directory.GetParent(live).FullName,"winhttp.dll"))) return false;
            try {return System.Reflection.AssemblyName.GetAssemblyName(core).Version.Major==5;}
            catch(BadImageFormatException) {return false;}
            catch(IOException) {return false;}
        }
    }
    static string Validate(string name) {
        if(String.IsNullOrEmpty(name) || name.Length>48 || name.Trim()!=name ||
           !Regex.IsMatch(name,@"\A[\p{L}\p{N}_ -]+\z") ||
           Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$",RegexOptions.IgnoreCase))
            throw new IOException("Use 1-48 letters, numbers, spaces, underscores or hyphens for the pack name.");
        return name;
    }
    static void Safe(string path) {
        if((File.Exists(path)||Directory.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Cannot manage a linked file or folder: "+path);
    }
    string Slot(string name) {
        string path=Path.Combine(library,Validate(name));
        Safe(path); return path;
    }
    public Profiles(string root,Action closed) {
        checkClosed=closed;
        if(!File.Exists(Path.Combine(root,"NuclearOption.exe")) || !Directory.Exists(Path.Combine(root,"NuclearOption_Data")))
            throw new IOException("Select the Nuclear Option game folder.");
        live=Path.Combine(root,"BepInEx");
        library=Path.Combine(root,"NO-ModInstaller-profiles");
        marker=Path.Combine(library,"active.txt");
        journal=Path.Combine(library,"switch.txt");
        Safe(live); Safe(library); Safe(marker); Safe(journal);
        Active=File.Exists(marker)?Validate(File.ReadAllText(marker)):Original;
        if(File.Exists(journal)) Recover();
        if(File.Exists(RenameJournal)) FinishRename();
    }
    public List<string> Names() {
        var names=new List<string>{Active};
        if(Directory.Exists(library)) foreach(var dir in Directory.GetDirectories(library)) {
            string name=Path.GetFileName(dir);
            if(!name.StartsWith(".") && !name.Equals(Active,StringComparison.OrdinalIgnoreCase))
                names.Add(Validate(name));
        }
        return names;
    }
    static void Write(string path,string value) {
        string temp=path+"."+Guid.NewGuid();
        File.WriteAllText(temp,value);
        if(File.Exists(path)) File.Replace(temp,path,null);
        else File.Move(temp,path);
    }
    public int Selection(int fallback) {
        return SelectionFor(Active,fallback);
    }
    int SelectionFor(string name,int fallback) {
        string path=Path.Combine(Slot(name),"selection.txt");
        Safe(path);
        int prefs;
        return File.Exists(path) && Int32.TryParse(File.ReadAllText(path),out prefs)?prefs:fallback;
    }
    public void Save(int prefs) {
        string dir=Directory.CreateDirectory(Slot(Active)).FullName;
        Write(Path.Combine(dir,"selection.txt"),prefs.ToString());
    }
    static void CopyTree(string from,string to) {
        Safe(from);
        Directory.CreateDirectory(to);
        if(!Directory.Exists(from)) return;
        foreach(string file in Directory.GetFiles(from)) {
            Safe(file); File.Copy(file,Path.Combine(to,Path.GetFileName(file)));
        }
        foreach(string dir in Directory.GetDirectories(from)) CopyTree(dir,Path.Combine(to,Path.GetFileName(dir)));
    }
    public void Create(string name,bool clone,int prefs) {
        CreateFrom(name,clone?Active:null,prefs);
    }
    public void CreateFrom(string name,string source,int prefs,Action<string> populate=null) {
        checkClosed();
        string dest=Available(name,null);
        bool clone=source!=null;
        if(clone && !Names().Contains(source)) throw new IOException("Unknown modpack.");
        string origin=clone && source!=Active?Slot(source):live;
        if(clone && source!=Active) prefs=SelectionFor(source,128);
        string temp=Path.Combine(library,"."+Guid.NewGuid());
        Directory.CreateDirectory(temp);
        try {
            foreach(string tree in Trees) {
                string path=Path.Combine(temp,tree);
                if(clone && tree!="cache" && tree!="Blueprinter_Cache") CopyTree(Path.Combine(origin,tree),path);
                else Directory.CreateDirectory(path);
            }
            if(clone && Directory.Exists(Slot(source))) {
                foreach(string dir in Directory.GetDirectories(Slot(source))) {
                    string leaf=Path.GetFileName(dir);
                    if(leaf==".disabled" || leaf.StartsWith("NO-Local-",StringComparison.OrdinalIgnoreCase))
                        CopyTree(dir,Path.Combine(temp,leaf));
                }
            }
            if(populate!=null) populate(temp);
            checkClosed();
            Write(Path.Combine(temp,"selection.txt"),(clone?prefs:128).ToString());
            Directory.Move(temp,dest);
        } finally { if(Directory.Exists(temp)) Directory.Delete(temp,true); }
    }
    // All incoming trees exist before switching. Their absence means they were moved
    // into the game, so an interrupted switch can be reversed without deleting files.
    void Recover() {
        checkClosed();
        string[] pair=File.ReadAllLines(journal);
        if(pair.Length!=2 || (Active!=pair[0] && Active!=pair[1])) throw new IOException("Inspect "+journal);
        string from=Slot(pair[0]), to=Slot(pair[1]);
        if(Active==pair[0]) foreach(string tree in Trees) {
            string src=Path.Combine(from,tree), dest=Path.Combine(to,tree), current=Path.Combine(live,tree);
            if(!Directory.Exists(dest)) Directory.Move(current,dest);
            if(Directory.Exists(src)) Directory.Move(src,current);
        }
        File.Delete(journal);
    }
    public void Switch(string name) {
        checkClosed();
        if(name==Active) return;
        if(!Names().Contains(name)) throw new IOException("Unknown modpack.");
        string from=Slot(Active),to=Slot(name);
        Directory.CreateDirectory(from);
        Directory.CreateDirectory(live);
        foreach(string tree in Trees) {
            string current=Path.Combine(live,tree), next=Path.Combine(to,tree), old=Path.Combine(from,tree);
            Safe(current); Safe(next);
            if(Directory.Exists(old)||File.Exists(old)||!Directory.Exists(next))
                throw new IOException(Lang.Text("Unexpected profile layout for {0}. No switch made.",tree));
        }
        Write(journal,Active+Environment.NewLine+name);
        try {
            foreach(string tree in Trees) {
                string current=Path.Combine(live,tree);
                if(Directory.Exists(current)) Directory.Move(current,Path.Combine(from,tree));
                else Directory.CreateDirectory(Path.Combine(from,tree));
                Directory.Move(Path.Combine(to,tree),current);
            }
            Write(marker,name);
            Active=name;
            File.Delete(journal);
        } catch {
            Recover(); throw;
        }
    }
}
