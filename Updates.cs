using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

partial class Pack {
    public const string Gpd="NO-GPD", Ext="CNO-Extensions", Hotas="NO-HOTAS", Input="Input Device Lock",
        Cno="CNO-EVIL", Weapons="Aryx Weapons Pack", Printer="Blueprinter", Graphics="Frame Generation",
        Camera="Loadout Camera", Vibration="NOControllerVibration";
    static readonly Dictionary<string,string> Owners=new Dictionary<string,string>{
        {Gpd,"dunlun/NO-GPD"},{Ext,"dunlun/CNO-Extensions"},{Hotas,"dunlun/NO-HOTAS"},
        {Camera,"hangarworkshopmods-maker/Nuclear-Option-LoadoutCamera"},{Vibration,"pauel3312/NOControllerVibration"},
        {Input,"dunlun/NOInputDeviceLock"},{Cno,Author},{Weapons,"Aryx3D/AryxWeaponryPack"},
        {Printer,"nikkorap/NOBlueprinter-Releases"},{Graphics,"Talon-One-Fighter-Squadron/nuclear-option-frame-generation"}
    };
    public sealed class Mod {
        public string name {get;set;}
        public string version {get;set;}
        public string url {get;set;}
        public string sha256 {get;set;}
        public string aryxUrl {get;set;}
        public string aryxSha256 {get;set;}
        public string description {get;set;}
        public string ru {get;set;}
        public string[] requires {get;set;}
        public string LocalizedDescription {get{return Lang.Russian?ru:description;}}
    }
    public readonly Dictionary<string,Mod> Catalog=new Dictionary<string,Mod>();
    public bool CheckedOnline {get;private set;}
    public sealed class Row {
        public string Name,Installed,State;
        public Mod Entry;
        public bool Update {get{return State=="Update available";}}
        public bool CanApply {get{return Update || State=="Not installed";}}
    }
    public readonly SortedDictionary<string,Row> Rows=new SortedDictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
    public int Pending {get{int n=0;foreach(var row in Rows.Values) if(row.Update) n++;return n;}}
    static Version Number(string value) {
        Version v;
        if(!System.Version.TryParse(value,out v)) throw new InvalidDataException("Invalid version: "+value);
        return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
    }
    static void ValidateAsset(string name,string url,string digest) {
        string prefix="https://github.com/"+Owners[name]+"/releases/download/";
        if(url==null || !url.StartsWith(prefix,StringComparison.Ordinal) ||
           !Regex.IsMatch(url.Substring(prefix.Length),@"\A[\w-][\w.-]*/[\w-][\w.-]*\.(zip|dll)\z") ||
           !Regex.IsMatch(digest??"",@"\A[a-f0-9]{64}\z")) throw new InvalidDataException("Invalid download: "+name);
    }
    public void ParseCatalog(string json) {
        var parsed=new Dictionary<string,Mod>();
        var entries=new JavaScriptSerializer().Deserialize<Mod[]>(json);
        if(entries==null) throw new InvalidDataException("Empty catalog");
        foreach(var m in entries) {
            if(m==null || !Owners.ContainsKey(m.name) || m.requires==null || String.IsNullOrEmpty(m.description) ||
               String.IsNullOrEmpty(m.ru)) throw new InvalidDataException("Invalid mod");
            Number(m.version);
            ValidateAsset(m.name,m.url,m.sha256);
            if(m.name==Gpd) ValidateAsset(Gpd,m.aryxUrl,m.aryxSha256);
            string required=m.name==Gpd || m.name==Ext?Cno:m.name==Weapons?Printer:null;
            if(m.requires.Length!=(required==null?0:1) || (required!=null && m.requires[0]!=required) ||
               (m.name==Cno && m.version!=EvilVersion)) throw new InvalidDataException("Unsupported dependency: "+m.name);
            parsed.Add(m.name,m);
        }
        if(parsed.Count!=Owners.Count) throw new InvalidDataException("Incomplete catalog");
        Catalog.Clear();
        foreach(var pair in parsed) Catalog.Add(pair.Key,pair.Value);
    }
    public void CheckCatalog(bool online) {
        CheckedOnline=online;
        using(var reader=new StreamReader(Resource("mods"))) ParseCatalog(reader.ReadToEnd());
        Warning="";
        if(!online) return;
        try {
            using(var client=Client(true)) {
                client.Encoding=Encoding.UTF8;
                ParseCatalog(client.DownloadString("https://raw.githubusercontent.com/"+Repo+"/main/catalog.json"));
            }
        } catch(Exception) {Warning="Using bundled catalog. Check your connection.";}
        Parallel.ForEach(new[]{Gpd,Ext,Hotas,Input,Weapons,Printer,Graphics,Camera,Vibration},
            new ParallelOptions{MaxDegreeOfParallelism=4},CheckCommunity);
    }
    static Asset FindAsset(Release release,string name,string filename) {
        foreach(var asset in release.assets) if(asset.name==filename && asset.digest!=null && asset.digest.StartsWith("sha256:")) {
            ValidateAsset(name,AssetUrl(name,release.tag_name,filename),asset.digest.Substring(7));
            return asset;
        }
        throw new InvalidDataException(filename);
    }
    static string AssetUrl(string name,string tag,string filename) {
        return "https://github.com/"+Owners[name]+"/releases/download/"+tag+"/"+filename;
    }
    void CheckCommunity(string name) {
        try {
            var m=Catalog[name];
            var release=Fetch(Owners[name]);
            string v=release.tag_name.TrimStart('v','V');
            if(name==Input) {
                foreach(var asset in release.assets) {
                    var match=Regex.Match(asset.name,@"^InputDeviceLock_([0-9.]+)\.zip$");
                    if(match.Success) v=match.Groups[1].Value;
                }
            }
            if(Number(v)<=Number(m.version)) return;
            string filename=Path.GetFileName(m.url).Replace(m.version,v);
            var primary=FindAsset(release,name,filename);
            if(name==Gpd) {
                var alt=FindAsset(release,name,Path.GetFileName(m.aryxUrl).Replace(m.version,v));
                m.aryxUrl=AssetUrl(name,release.tag_name,alt.name);
                m.aryxSha256=alt.digest.Substring(7);
            }
            m.url=AssetUrl(name,release.tag_name,primary.name);
            m.sha256=primary.digest.Substring(7);
            m.version=v;
        } catch(Exception) {if(Warning=="") Warning="Some GitHub checks failed. Using catalog versions.";}
    }
    static string Target(string name) {
        switch(name) {
            case Gpd:return Personal[0];
            case Ext:return Personal[1];
            case Hotas:return Plugins+"NO-HOTAS/NoHotas.dll";
            case Input:return Plugins+"InputDeviceLock.dll";
            case Camera:return Plugins+"LoadoutCamera.dll";
            case Vibration:return Plugins+"Pauel3312.NOControllerVibration.dll";
            case Cno:return Evil;
            case Graphics:return Plugins+"NuclearOptionDLSS/NuclearOptionDLSS.dll";
            default:return null;
        }
    }
    // Read metadata as data only. Some plugins omit AssemblyVersion but include
    // the three length-prefixed strings of a BepInPlugin attribute.
    static string InstalledVersion(string file) {
        try {
            if(!File.Exists(file) || (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0) return null;
            var suffix=Regex.Match(Path.GetFileName(file),@"^(?:AryxWeaponsPack|Blueprinter)_(\d+\.\d+\.\d+(?:\.\d+)?)\.dll$",RegexOptions.IgnoreCase);
            var v=AssemblyName.GetAssemblyName(file).Version;
            Version fromName;
            if(suffix.Success && System.Version.TryParse(suffix.Groups[1].Value,out fromName)) return suffix.Groups[1].Value;
            if(v.Major+v.Minor+v.Build+v.Revision>0) return v.ToString(v.Revision==0?3:4);
            if(new FileInfo(file).Length>16777216) return null;
            var bytes=File.ReadAllBytes(file);
            for(int i=0;i<bytes.Length-12;i++) {
                if(bytes[i]!=1 || bytes[i+1]!=0) continue;
                int p=i+2;
                for(int s=0;s<2 && p<bytes.Length;s++) p+=bytes[p]+1;
                if(p>=bytes.Length) continue;
                int length=bytes[p++];
                if(length<5 || length>24 || p+length+2>bytes.Length || bytes[p+length]!=0 || bytes[p+length+1]!=0) continue;
                string version=Encoding.ASCII.GetString(bytes,p,length);
                Version valid;
                if(Regex.IsMatch(version,@"^\d+\.\d+\.\d+(?:\.\d+)?$") && System.Version.TryParse(version,out valid)) return version;
            }
        } catch(BadImageFormatException) {} catch(IOException) {} catch(UnauthorizedAccessException) {}
        return null;
    }
    public void Scan(Profiles profiles,Dictionary<string,Profiles.LocalMod> inventory) {
        Rows.Clear();
        var keys=new HashSet<string>(Catalog.Keys,StringComparer.OrdinalIgnoreCase);
        keys.UnionWith(inventory.Keys);
        foreach(string key in keys) {
            Mod m; Catalog.TryGetValue(key,out m);
            var row=new Row{Name=key,Entry=m,State=m==null?"Local only":key==Graphics?"Graphics setup":"Not installed"};
            Rows.Add(key,row);
            Profiles.LocalMod local;
            if(!inventory.TryGetValue(key,out local)) continue;
            if(!profiles.IsOn(local)) {row.State="Enable first";continue;}
            var disk=local as Profiles.DiskMod;
            if(disk==null) {row.State="Local only";continue;}
            string path=Path.Combine(profiles.Plugins,disk.Leaf);
            string target=Target(key);
            if(disk.DirectoryEntry && target!=null) path=Path.Combine(path,Path.GetFileName(target));
            row.Installed=InstalledVersion(path);
            if(m==null || key==Graphics) continue;
            if((target==null && disk.DirectoryEntry) ||
               (target!=null && !String.Equals(Path.GetFullPath(path),Path.GetFullPath(Path.Combine(profiles.Plugins,target.Substring(Plugins.Length))),StringComparison.OrdinalIgnoreCase)))
                {row.State="Local only";continue;}
            if(row.Installed==null) {row.State="Unknown version";continue;}
            int diff=Number(row.Installed).CompareTo(Number(m.version));
            row.State=diff<0?"Update available":diff==0?"Up to date":"Newer local build";
        }
    }
    public HashSet<string> Plan(IEnumerable<string> selected,bool selectedInstall=false) {
        var result=new HashSet<string>();
        foreach(string key in selected) {
            Row row=Rows[key];
            if(row.CanApply || (selectedInstall && row.State=="Up to date")) result.Add(key);
        }
        if(result.Contains(Weapons) && Rows[Weapons].State=="Not installed" && Rows[Gpd].State=="Up to date")
            result.Add(Gpd);
        foreach(string key in new List<string>(result)) {
            foreach(string dep in Catalog[key].requires) {
                var row=Rows[dep];
                if(row.CanApply) result.Add(dep);
                else if(row.State!="Up to date" && !(dep==Printer && row.State=="Newer local build"))
                    throw new IOException(Lang.Text("Enable a compatible version of {0} first.",dep));
            }
        }
        return result;
    }
    public void Prepare(HashSet<string> plan,bool aryx) {
        Files.Clear();
        Aryx=Blue=Frame=null;
        foreach(string key in plan) {
            var m=Catalog[key];
            bool variant=key==Gpd && aryx;
            string url=variant?m.aryxUrl:m.url, digest=variant?m.aryxSha256:m.sha256;
            string[] parts=url.Split('/');
            string leaf=parts[parts.Length-1];
            using(var stream=(MemoryStream)Download(Owners[key],parts[parts.Length-2],leaf,"sha256:"+digest)) {
                switch(key) {
                    case Camera: case Vibration:
                        if(leaf!=Path.GetFileName(Target(key))) throw new InvalidDataException(leaf);
                        Files.Add(Target(key),stream.ToArray());break;
                    case Gpd: case Input:
                        string source=key==Gpd?"NO-GPD.dll":"InputDeviceLock/InputDeviceLock.dll";
                        Read(stream,new[]{source});
                        Files[variant?Profile:Target(key)]=Files[source];
                        Files.Remove(source);break;
                    case Ext: Read(stream,new[]{Personal[1],Personal[2],Personal[3]});break;
                    case Cno: case Hotas: Read(stream,new[]{Target(key)});break;
                    case Printer: case Weapons:
                        string prefix=key==Printer?"Blueprinter_":"AryxWeaponsPack_";
                        if(leaf!=prefix+m.version+".dll") throw new InvalidDataException(leaf);
                        Files.Add(Plugins+leaf,stream.ToArray());
                        if(key==Printer) Blue=m.version; else Aryx=m.version;
                        break;
                    case Graphics: Frame=m.version;graphics=stream.ToArray();break;
                }
            }
        }
    }
}
