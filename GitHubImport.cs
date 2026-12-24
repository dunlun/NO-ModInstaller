using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Pack {
    public static string RepositoryName(string address) {
        var m=Regex.Match(address.Trim(),@"\A(?:https://github\.com/)?([a-z0-9][a-z0-9-]{0,38}/[a-z0-9_-][a-z0-9_.-]{0,99})(?:/releases(?:/latest)?)?/?\z",RegexOptions.IgnoreCase);
        if(!m.Success) throw new IOException("Enter a public GitHub repository URL.");
        return Regex.Replace(m.Groups[1].Value,@"\.git$","",RegexOptions.IgnoreCase);
    }
    public Release PluginRelease(string repo) {
        if(RepositoryName(repo)!=repo) throw new IOException("Enter a public GitHub repository URL.");
        foreach(var pair in Owners) if(String.Equals(pair.Value,repo,StringComparison.OrdinalIgnoreCase))
            throw new IOException(Lang.Text("Already in catalog: {0}",pair.Key));
        var release=Fetch(repo);
        var files=new List<Asset>();
        if(release!=null && release.assets!=null && Regex.IsMatch(release.tag_name??"",@"\A[\w-][\w.-]*\z"))
            foreach(var asset in release.assets) {
                if(asset.size<=0 || asset.size>134217728 || !Regex.IsMatch(asset.digest??"",@"\Asha256:[a-f0-9]{64}\z")) continue;
                if(!Regex.IsMatch(asset.name??"",@"\A[a-z0-9_-][a-z0-9_.-]{0,119}\.(dll|zip)\z",RegexOptions.IgnoreCase) ||
                   Regex.IsMatch(asset.name,@"^(CON|AUX|PRN|NUL|COM[0-9]|LPT[0-9])\.",RegexOptions.IgnoreCase)) continue;
                files.Add(asset);
            }
        if(files.Count==0) throw new IOException("No supported DLL or ZIP with a GitHub checksum.");
        release.assets=files.ToArray();
        return release;
    }
    public static void ImportAsset(Profiles library,string repo,Release release,int index) {
        var asset=release.assets[index];
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"NO-Import-"+Guid.NewGuid())).FullName;
        try {
            string path=Path.Combine(dir,asset.name);
            using(var data=Download(repo,release.tag_name,asset.name,asset.digest))
            using(var file=File.Open(path,FileMode.CreateNew)) data.CopyTo(file);
            library.Import(path);
        } finally {Directory.Delete(dir,true);}
    }
}

sealed class GitHubImport : Form {
    readonly Profiles library;
    readonly TextBox url=new TextBox{MaxLength=210,BackColor=Theme.Field,ForeColor=Theme.White};
    readonly DarkList files=new DarkList();
    readonly Label message=new Label{ForeColor=Theme.Muted};
    readonly ModernButton find,add;
    bool busy;
    string repo;
    Pack.Release release;
    public GitHubImport(Profiles profiles) {
        library=profiles;
        Theme.Window(this);Text=Lang.Text("Add mods");
        Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowInTaskbar=false;
        ClientSize=new Size(584,366);
        var catalog=new ModernButton{Text=Lang.Text("Browse catalog"),Glyph="packs",Fill=Theme.Tint,DialogResult=DialogResult.Yes};
        catalog.SetBounds(20,18,544,44);
        var label=new Label{Text=Lang.Text("GitHub repository URL"),ForeColor=Theme.Mint};
        find=new ModernButton{Text=Lang.Text("Find release")};
        add=new ModernButton{Text=Lang.Text("Add mod"),Fill=Theme.Mint,Enabled=false};
        var local=new ModernButton{Text=Lang.Text("Local DLL / ZIP"),Glyph="folder",DialogResult=DialogResult.Retry};
        var cancel=new ModernButton{Text=Lang.Text("Cancel"),DialogResult=DialogResult.Cancel};
        label.SetBounds(18,18,540,24);url.SetBounds(20,54,377,28);
        find.SetBounds(407,45,157,42);files.SetBounds(20,104,544,38);
        message.SetBounds(18,156,548,70);
        message.Text=Lang.Text("Choose a trusted plugin-only release or add local files. Imports start disabled.");
        local.SetBounds(20,240,195,44);cancel.SetBounds(264,240,134,44);add.SetBounds(408,240,156,44);
        foreach(Control item in new Control[]{label,url,find,files,message,local,cancel,add}) item.Top+=62;
        Controls.AddRange(new Control[]{catalog,label,url,find,files,message,local,cancel,add});
        AcceptButton=find;CancelButton=cancel;
        url.TextChanged+=delegate {files.Items.Clear();add.Enabled=false;release=null;};
        find.Click+=async delegate {
            await Work(async delegate {
                add.Enabled=false;files.Items.Clear();
                repo=Pack.RepositoryName(url.Text);
                release=await Task.Run(()=>new Pack().PluginRelease(repo));
                foreach(var asset in release.assets) files.Items.Add(asset.name);
                files.SelectedIndex=0;
                message.Text=repo+"   /   "+release.tag_name+"\n"+Lang.Text("Only add mods you trust.");
                add.Enabled=true;
            });
        };
        add.Click+=async delegate {
            int index=files.SelectedIndex;
            if(index<0 || release==null) return;
            bool success=await Work(()=>Task.Run(()=>Pack.ImportAsset(library,repo,release,index)));
            if(success) DialogResult=DialogResult.OK;
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
    }
    async Task<bool> Work(Func<Task> action) {
        busy=true;Enabled=false;UseWaitCursor=true;
        try {await action();return true;}
        catch(Exception e) {message.Text=Lang.Error(e.Message);return false;}
        finally {busy=false;Enabled=true;UseWaitCursor=false;}
    }
}
