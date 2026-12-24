using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

// Shared packs contain catalog names only. A shared file cannot specify a
// download URL, executable, install path, configuration or setup arguments.
sealed class SharedPack {
    public int format {get;set;}
    public string name {get;set;}
    public string[] mods {get;set;}
}

partial class Pack {
    public string Export(Profiles.PackInfo profile,out List<string> skipped) {
        var names=new List<string>();
        skipped=new List<string>();
        foreach(string name in profile.Mods) {
            if(!Catalog.ContainsKey(name) || profile.Imports.Contains(name)) skipped.Add(name);
            else names.Add(name);
        }
        return new JavaScriptSerializer().Serialize(new SharedPack{format=1,name=profile.Name,mods=names.ToArray()});
    }
    public SharedPack ReadShared(string path) {
        string json;
        if(path==null) {
            using(var reader=new StreamReader(Resource("preset"))) json=reader.ReadToEnd();
        } else {
            if(new FileInfo(path).Length>16384) throw new IOException("Invalid modpack file.");
            json=File.ReadAllText(path);
        }
        var data=new JavaScriptSerializer{MaxJsonLength=16384,RecursionLimit=6}.Deserialize<SharedPack>(json);
        if(data==null || data.format!=1 || data.mods==null || data.mods.Length>Catalog.Count ||
            String.IsNullOrWhiteSpace(data.name) || data.name.Length>48) throw new IOException("Invalid modpack file.");
        var chosen=new HashSet<string>();
        foreach(var name in data.mods) {
            if(name==null || !Catalog.ContainsKey(name)) throw new IOException("Invalid modpack file.");
            chosen.Add(name);
            chosen.UnionWith(Catalog[name].requires);
        }
        data.mods=new List<string>(chosen).ToArray();
        return data;
    }
    public string Preview(SharedPack shared) {
        var lines=new List<string>();
        foreach(var key in shared.mods) {
            if(key!=Graphics) lines.Add(key+"  "+Catalog[key].version+"   /   "+Owners[key]);
        }
        if(Array.IndexOf(shared.mods,Graphics)>=0) lines.Add("\n"+Lang.Text("Choose Graphics setup separately after switching."));
        return String.Join("\n",lines);
    }
    public void PopulatePack(string stage,SharedPack shared) {
        var plan=new HashSet<string>(shared.mods);
        plan.Remove(Graphics);
        Prepare(plan,plan.Contains(Weapons));
        foreach(var file in Files) {
            string key=file.Key==Profile?Personal[0]:file.Key;
            if(!key.StartsWith(Plugins,StringComparison.Ordinal)) throw new InvalidDataException(key);
            string target=Path.Combine(stage,key.Substring("BepInEx/".Length));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            using(var output=File.Open(target,FileMode.CreateNew)) output.Write(file.Value,0,file.Value.Length);
        }
    }
}

partial class Profiles {
    public void ImportPack(string name,SharedPack shared,Pack catalog) {
        CreateFrom(name,null,128,delegate(string stage) {
            catalog.PopulatePack(stage,shared);
            // Install only the shared loader, leaving the active plugin tree alone.
            new Pack().Install(Directory.GetParent(live).FullName,false,false);
        });
    }
}
