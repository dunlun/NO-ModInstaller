using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

partial class Profiles {
    // Keep a plugin folder intact: native runtimes and other support DLLs are not
    // independently switchable plugins. Standalone DLLs keep their original path.
    public sealed class DiskMod : LocalMod {
        public readonly string Root, Leaf, Key, PackName;
        public readonly bool DirectoryEntry;
        public DiskMod(string root,string leaf,string key,string title,string pack,bool directory)
            :base(Guid.Empty,title) {
            Root=root; Leaf=leaf; Key=key; PackName=pack; DirectoryEntry=directory;
        }
    }
    static string KeyFor(string leaf) {
        string stem=Path.GetFileNameWithoutExtension(PluginKey(leaf.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)?leaf:leaf+".dll"));
        switch(stem.ToLowerInvariant()) {
            case "cnoevil": return "CNO-EVIL";
            case "cnoextensions": return "CNO-Extensions";
            case "aryxweaponspack": return "Aryx Weapons Pack";
            case "nuclearoptiondlss": return "Frame Generation";
            case "nohotas": return "NO-HOTAS";
            case "inputdevicelock": return "Input Device Lock";
            case "loadoutcamera": return "Loadout Camera";
            case "pauel3312.nocontrollervibration": return "NOControllerVibration";
            default: return stem;
        }
    }
    static bool HasPlugin(string folder) {
        Safe(folder);
        foreach(string path in Directory.GetFiles(folder,"*.dll"))
            if(Path.GetExtension(path).Equals(".dll",StringComparison.OrdinalIgnoreCase)) return true;
        foreach(string child in Directory.GetDirectories(folder)) if(HasPlugin(child)) return true;
        return false;
    }
    void Scan(Dictionary<string,LocalMod> items,string root,string pack) {
        Safe(root);
        string plugins=Path.Combine(root,"plugins");
        Safe(plugins);
        if(!Directory.Exists(plugins)) return;
        foreach(string path in Directory.GetFileSystemEntries(plugins)) {
            string leaf=Path.GetFileName(path);
            Safe(path);
            bool dir=Directory.Exists(path);
            if(dir) {
                if(Regex.IsMatch(leaf,@"^NO-Local-[a-f0-9]{32}$",RegexOptions.IgnoreCase)
                   && File.Exists(Path.Combine(Catalog,leaf.Substring(9),"name.txt"))) continue;
                if(!HasPlugin(path)) continue;
            } else if(!leaf.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)) continue;
            string key=KeyFor(leaf);
            if(!items.ContainsKey(key)) items.Add(key,new DiskMod(root,leaf,key,key,pack,dir));
        }
    }
    public Dictionary<string,LocalMod> Inventory() {
        var items=new Dictionary<string,LocalMod>(StringComparer.OrdinalIgnoreCase);
        var names=Names();
        // Prefer live files, then copies disabled in this pack, then other packs.
        Scan(items,live,Active);
        Scan(items,Path.Combine(Slot(Active),".disabled"),Active);
        var imported=Mods();
        foreach(var mod in imported) if(IsOn(mod)) items[KeyFor(mod.Name)]=mod;
        foreach(string name in names) if(name!=Active) Scan(items,Slot(name),name);
        foreach(string name in names) if(name!=Active) Scan(items,Path.Combine(Slot(name),".disabled"),name);
        foreach(var mod in imported) {
            string key=KeyFor(mod.Name);
            if(!items.ContainsKey(key)) items.Add(key,mod);
            else if(items[key]!=mod) items[mod.Name+" (import)"]=mod;
        }
        return items;
    }
    static void MoveUnit(string from,string to) {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if(Directory.Exists(from)) Directory.Move(from,to);
        else File.Move(from,to);
    }
    void SetDisk(DiskMod mod,bool on) {
        string slot=Slot(Active), disabled=Path.Combine(slot,".disabled");
        Safe(disabled);
        string root=on?mod.Root:live;
        string dest=on?live:disabled;
        bool copy=on && root!=disabled;
        var files=new List<string>{Path.Combine("plugins",mod.Leaf)};
        string patcher=Path.Combine("patchers",mod.DirectoryEntry?mod.Leaf:Path.GetFileNameWithoutExtension(mod.Leaf));
        if(Directory.Exists(Path.Combine(root,patcher))) files.Add(patcher);
        foreach(string rel in files) {
            string source=Path.Combine(root,rel),target=Path.Combine(dest,rel);
            Safe(root); Safe(Path.GetDirectoryName(source)); Safe(source);
            Safe(Path.GetDirectoryName(target)); Safe(target);
            if(File.Exists(target)||Directory.Exists(target)) throw new IOException(Lang.Text("Already installed: {0}",rel));
        }
        if(on && Directory.Exists(Plugins)) {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DllNames(Plugins,names,false);
            if(mod.DirectoryEntry) DllNames(Path.Combine(root,files[0]),names,true);
            else if(names.Contains(PluginKey(mod.Leaf))) throw new IOException(Lang.Text("Already installed: {0}",mod.Leaf));
        }
        string stage=Path.Combine(slot,".copy-"+Guid.NewGuid());
        var moved=new Stack<string>();
        try {
            if(copy) {
                foreach(string rel in files) {
                    string source=Path.Combine(root,rel),target=Path.Combine(stage,rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if(Directory.Exists(source)) CopyTree(source,target);
                    else File.Copy(source,target);
                }
                root=stage;
            }
            checkClosed();
            foreach(string rel in files) {
                MoveUnit(Path.Combine(root,rel),Path.Combine(dest,rel));
                moved.Push(rel);
            }
        } catch {
            foreach(string rel in moved) MoveUnit(Path.Combine(dest,rel),Path.Combine(root,rel));
            throw;
        } finally {if(Directory.Exists(stage)) Directory.Delete(stage,true);}
    }
    public void EnableWithDependency(LocalMod mod,LocalMod dependency) {
        if(dependency==null || IsOn(dependency)) {SetMod(mod,true);return;}
        SetMod(dependency,true);
        try {SetMod(mod,true);}
        catch {SetMod(dependency,false);throw;}
    }
}
