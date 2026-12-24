using System;
using System.Collections.Generic;
using System.IO;

partial class Profiles {
    public sealed class PackInfo {
        public string Name,TrashId;
        public DateTime Deleted;
        public List<string> Mods;
        public List<string> Imports=new List<string>();
    }
    string RenameJournal {get{return Path.Combine(library,"rename.txt");}}
    string OrderFile {get{return Path.Combine(library,"order.txt");}}
    string Trash {get{string dir=Path.Combine(library,".trash");Safe(dir);return dir;}}

    string Available(string name,string except) {
        string dest=Slot(name);
        if(except!=null && String.Equals(except,name,StringComparison.OrdinalIgnoreCase)) return dest;
        if(String.Equals(Active,name,StringComparison.OrdinalIgnoreCase) || Directory.Exists(dest) || File.Exists(dest))
            throw new IOException("A modpack with that name already exists.");
        return dest;
    }
    public int SortMode {
        get {
            Safe(OrderFile);
            if(!File.Exists(OrderFile)) return 0;
            using(var file=File.OpenText(OrderFile)) {
                int mode;
                return Int32.TryParse(file.ReadLine(),out mode) && mode>=0 && mode<=2?mode:0;
            }
        }
    }
    // Display order is independent of the order in which the plugin scanner resolves duplicates.
    List<string> ManualOrder() {
        var names=Names();
        Safe(OrderFile);
        if(!File.Exists(OrderFile)) return names;
        var ordered=new List<string>();
        var lines=File.ReadAllLines(OrderFile);
        for(int i=1;i<lines.Length;i++) if(names.Remove(lines[i])) ordered.Add(lines[i]);
        ordered.AddRange(names);
        return ordered;
    }
    public List<string> DisplayNames() {
        int mode=SortMode;
        if(mode==0) return ManualOrder();
        var names=Names();
        names.Sort(delegate(string a,string b) {
            return StringComparer.CurrentCultureIgnoreCase.Compare(Lang.Profile(a),Lang.Profile(b));
        });
        if(mode==2) names.Reverse();
        return names;
    }
    void StoreOrder(int mode,List<string> names) {
        Directory.CreateDirectory(library);
        Safe(OrderFile);
        Write(OrderFile,mode+Environment.NewLine+String.Join(Environment.NewLine,names));
    }
    public void SortPacks(int mode) {
        if(mode<0 || mode>2) throw new ArgumentOutOfRangeException("mode");
        StoreOrder(mode,ManualOrder());
    }
    public void Reorder(string name,int delta) {
        var names=DisplayNames();
        int i=names.IndexOf(name);
        if(i<0 || i+delta<0 || i+delta>=names.Count) return;
        names.RemoveAt(i); names.Insert(i+delta,name);
        StoreOrder(0,names);
    }
    public void Rename(string name,string next) {
        checkClosed();
        if(!Names().Contains(name)) throw new IOException("Unknown modpack.");
        if(name==next) return;
        Available(next,name);
        string source=Slot(name);
        if(name==Active) Directory.CreateDirectory(source);
        var names=ManualOrder();
        names[names.IndexOf(name)]=next;
        if(File.Exists(RenameJournal) || Directory.Exists(Path.Combine(library,".renaming")))
            throw new IOException("Inspect "+RenameJournal);
        Write(RenameJournal,name+Environment.NewLine+next);
        FinishRename();
        StoreOrder(SortMode,names);
    }
    // Allow case-only changes on Windows. The live BepInEx trees stay in place.
    void FinishRename() {
        checkClosed(); Safe(RenameJournal);
        var pair=File.ReadAllLines(RenameJournal);
        if(pair.Length!=2) throw new IOException("Inspect "+RenameJournal);
        string source=Slot(pair[0]),dest=Slot(pair[1]),temp=Path.Combine(library,".renaming");
        Safe(temp);
        if(!Directory.Exists(temp) && Directory.Exists(source)) {
            try {Directory.Move(source,temp);}
            catch {File.Delete(RenameJournal);throw;}
        }
        if(Directory.Exists(temp)) {
            try {Directory.Move(temp,dest);}
            catch {Directory.Move(temp,source);File.Delete(RenameJournal);throw;}
        }
        if(!Directory.Exists(dest)) throw new IOException("Inspect "+RenameJournal);
        if(Active==pair[0]) {
            try {Write(marker,pair[1]);}
            catch {Directory.Move(dest,temp);Directory.Move(temp,source);File.Delete(RenameJournal);throw;}
            Active=pair[1];
        }
        File.Delete(RenameJournal);
    }
    public void DeletePack(string name) {
        checkClosed();
        if(String.Equals(name,Active,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Switch to another pack before deleting the active pack.");
        if(!Names().Contains(name)) throw new IOException("Unknown modpack.");
        Directory.CreateDirectory(Trash);
        Directory.Move(Slot(name),Path.Combine(Trash,DateTime.UtcNow.Ticks+"_"+name));
    }
    public void RestorePack(string id,string name) {
        checkClosed();
        if(String.IsNullOrEmpty(id) || Path.GetFileName(id)!=id || id.IndexOf('_')<1)
            throw new IOException("Unknown modpack.");
        Validate(id.Substring(id.IndexOf('_')+1));
        long ticks;
        if(!Int64.TryParse(id.Substring(0,id.IndexOf('_')),out ticks)) throw new IOException("Unknown modpack.");
        string path=Path.Combine(Trash,id);
        Safe(path);
        Directory.Move(path,Available(name,null));
    }
    PackInfo Describe(string name,string root,List<LocalMod> imports) {
        var enabled=new Dictionary<string,LocalMod>(StringComparer.OrdinalIgnoreCase);
        Scan(enabled,root,name);
        var titles=new List<string>(enabled.Keys);
        var info=new PackInfo{Name=name,Mods=titles};
        foreach(var mod in imports) if(Directory.Exists(Path.Combine(root,"plugins",mod.Folder))) {
            titles.Add(mod.Name);
            info.Imports.Add(mod.Name);
        }
        titles.Sort(StringComparer.CurrentCultureIgnoreCase);
        return info;
    }
    public List<PackInfo> DescribePacks(bool deleted) {
        var result=new List<PackInfo>();
        var imports=Mods();
        if(!deleted) {
            foreach(var name in DisplayNames()) result.Add(Describe(name,name==Active?live:Slot(name),imports));
        } else if(Directory.Exists(Trash)) {
            foreach(var path in Directory.GetDirectories(Trash)) {
                string id=Path.GetFileName(path);
                int split=id.IndexOf('_');
                long ticks;
                if(split<=0 || !Int64.TryParse(id.Substring(0,split),out ticks)) continue;
                var info=Describe(Validate(id.Substring(split+1)),path,imports);
                info.Deleted=new DateTime(ticks,DateTimeKind.Utc).ToLocalTime();
                info.TrashId=id;
                result.Add(info);
            }
            result.Sort((a,b)=>b.Deleted.CompareTo(a.Deleted));
        }
        return result;
    }
}
