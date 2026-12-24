using System;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;

class Tests : Pack {
    class TestWindow : Launcher {
        public TestWindow():base(false) {}
        public bool Press(Keys key) {
            Message message=Message.Create(Handle,0x100,(IntPtr)key,IntPtr.Zero);
            return ProcessCmdKey(ref message,key);
        }
    }
    protected override void CheckClosed() {}
    class SampleRepo : Pack {
        protected override Release Fetch(string repo) {
            return new Release{tag_name="v1.5.1",assets=new[]{
                new Asset{name="../plugin.dll",size=5,digest="sha256:"+Catalog[Camera].sha256},
                new Asset{name="missing-checksum.zip",size=5},
                new Asset{name="LoadoutCamera.dll",size=12345,digest="sha256:"+Catalog[Camera].sha256}
            }};
        }
    }
    void Refresh(bool aryx=false,bool blue=false,bool frame=false,bool evil=true) {
        CheckCatalog(false);
        var plan=new System.Collections.Generic.HashSet<string>();
        if(evil) plan.UnionWith(new[]{Cno,Ext,Gpd});
        if(aryx) plan.Add(Weapons);
        if(blue||aryx) plan.Add(Printer);
        if(frame) plan.Add(Graphics);
        Prepare(plan,aryx);
    }
    class NewEvilRelease : Pack {
        public string Digest="sha256:"+new string('a',64);
        protected override Release Fetch(string repo) {
            if(repo!="croezus/CNO-EVIL") throw new Exception(repo);
            return new Release{tag_name="v99.1.0",assets=new[]{
                new Asset{name="CNO-EVIL-NOMM.zip",digest="sha256:"+new string('b',64)},
                new Asset{name="CNO-EVIL-v99.1.0.zip",digest=Digest}
            }};
        }
    }
    static void CheckEvil(Profiles profiles) {
        var sample=new NewEvilRelease();
        sample.CheckCatalog(false);
        var mod=sample.Catalog[Cno];
        string fallback=mod.version;
        sample.Digest=null;
        sample.CheckCommunity(Cno);
        Assert(mod.version==fallback && sample.Warning!="");
        sample.Digest="sha256:"+new string('a',64);
        sample.CheckCommunity(Cno);
        Assert(mod.version=="99.1.0" && mod.sha256==new string('a',64) &&
            mod.url=="https://github.com/croezus/CNO-EVIL/releases/download/v99.1.0/CNO-EVIL-v99.1.0.zip");
        sample.Scan(profiles,profiles.Inventory());
        Assert(sample.Rows[Cno].Update && sample.Plan(new[]{Cno}).SetEquals(new[]{Cno}));
        if(Environment.GetEnvironmentVariable("NO_LIVE_CNO")=="1") {
            var live=new Pack();
            live.CheckCatalog(false);
            live.Catalog[Cno].version="0.0.0";
            live.Catalog[Cno].url=live.Catalog[Cno].url.Replace(fallback,"0.0.0");
            live.CheckCommunity(Cno);
            Assert(live.Warning=="" && live.Catalog[Cno].version!="0.0.0");
            live.Prepare(new System.Collections.Generic.HashSet<string>{Cno},false);
            Assert(live.Files.ContainsKey(Evil));
            Console.WriteLine("Live CNO-EVIL: "+live.Catalog[Cno].url);
        }
        Console.WriteLine("CNO-EVIL update detection, standard ZIP selection and missing checksum fallback passed");
    }
    static void Assert(bool check) { if(!check) throw new Exception("Test failed"); }
    static void Picture(Form view,string file) {
        using(var image=new System.Drawing.Bitmap(view.Width,view.Height)) {
            view.DrawToBitmap(image,new System.Drawing.Rectangle(0,0,view.Width,view.Height));
            image.Save(Path.Combine(Path.GetTempPath(),"opencode",file));
        }
    }
    static void CheckCleanInstall(string root,Profiles profiles,Pack pack) {
        Assert(!profiles.LoaderReady);
        profiles.Save(4095);
        var preset=pack.ReadShared(null);
        ExpectRefusal(()=>profiles.ImportPack("Flight",preset,pack));
        using(var window=new Launcher(false){Opacity=0,ShowInTaskbar=false}) {
            foreach(Control c in window.Controls) if(c is FolderPath) c.Text=root;
            window.Show();Application.DoEvents();
            while(!window.Enabled) {Application.DoEvents();System.Threading.Thread.Sleep(10);}
            Assert(((ModGrid)window.Controls["localMods"]).Count==0 && window.Controls["loader"].Enabled && !window.Controls["addMods"].Enabled);
            foreach(Control c in window.Controls) if(c is FolderPath) c.Text=@"D:\SteamLibrary\steamapps\common\Nuclear Option";
            Picture(window,"clean-install.png");
        }
        using(var preview=new PackPreview(pack,preset,false){Opacity=0}) {
            preview.Show();Application.DoEvents();
            Assert(!preview.Controls["downloadPack"].Enabled);
        }
        Assert(profiles.Names().Count==1 && profiles.Inventory().Count==0 && !profiles.LoaderReady);
        new Tests().Install(root,false,false);
        Assert(profiles.LoaderReady && profiles.Inventory().Count==0);
        foreach(bool ru in new[]{true,false}) {
            Lang.Russian=ru;
            string opened=null;
            using(var preview=new PackPreview(pack,preset,true,url=>opened=url){Opacity=0}) {
                preview.Show();Application.DoEvents();
                var table=(DataGridView)preview.Controls["previewMods"];
                Assert(table.Rows.Count==9 && preview.Controls["downloadPack"].Enabled);
                foreach(DataGridViewRow row in table.Rows) {
                    string key=(string)row.Cells[0].Value;
                    Assert(key!=Graphics && row.Cells["repository"] is DataGridViewLinkCell);
                    opened=null;
                    typeof(DataGridView).GetMethod("OnCellContentClick",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance,
                        null,new[]{typeof(DataGridViewCellEventArgs)},null).Invoke(table,new object[]{new DataGridViewCellEventArgs(4,row.Index)});
                    Assert(opened!=null && pack.Catalog[key].url.StartsWith(opened+"/releases/download/"));
                    if(key==Cno) Assert(opened=="https://github.com/croezus/CNO-EVIL");
                }
                Picture(preview,ru?"pack-preview-ru.png":"pack-preview.png");
                preview.Close();
            }
        }
        Assert(profiles.Names().Count==1 && profiles.Inventory().Count==0);
        Console.WriteLine("Clean install, loader-only path, preview before download and cancellation passed");
    }
    static void CheckUpdates(string root) {
        var pack=new Tests();
        pack.CheckCatalog(Environment.GetEnvironmentVariable("NO_LIVE_CATALOG")=="1");
        if(pack.Warning!="") throw new Exception(pack.Warning);
        string json=File.ReadAllText("catalog.json");
        bool rejected=false;
        try {pack.ParseCatalog(json.Replace("https://github.com/","https://example.com/"));} catch(InvalidDataException) {rejected=true;}
        Assert(rejected);
        Directory.CreateDirectory(Path.Combine(root,"NuclearOption_Data"));
        File.WriteAllText(Path.Combine(root,"NuclearOption.exe"),"stub");
        var profiles=new Profiles(root,delegate{});
        CheckCleanInstall(root,profiles,pack);
        pack.Scan(profiles,profiles.Inventory());
        using(var browse=new UpdateWindow(pack,"Flight group",true){Opacity=0}) {
            browse.Show();Application.DoEvents();
            Assert(((DataGridView)browse.Controls["updates"]).Rows.Count==10);
            Picture(browse,"catalog.png");
        }
        Assert(pack.Plan(new[]{Ext}).SetEquals(new[]{Cno,Ext}));
        Assert(pack.Plan(new[]{Weapons}).SetEquals(new[]{Weapons,Printer}));
        var plan=pack.Plan(new[]{Hotas,Input,Gpd,Ext});
        pack.Prepare(plan,false);
        pack.Install(root,true,true);
        pack.Scan(profiles,profiles.Inventory());
        foreach(string key in plan) {
            var row=pack.Rows[key];
            Console.WriteLine(key+" "+row.Installed+" / "+row.State);
            Assert(row.State=="Up to date");
        }
        Assert(pack.Pending==0);
        CheckEvil(profiles);
        string prior=Path.Combine("dist","NO-ModPack-1.1.1.zip");
        if(File.Exists(prior)) {
            using(var zip=new ZipArchive(File.OpenRead(prior))) foreach(var entry in zip.Entries) {
                string path=entry.FullName.Replace('\\','/');
                if(path!=Personal[0] && path!=Personal[1]) continue;
                using(var stream=entry.Open()) using(var dest=File.Create(Path.Combine(root,path))) stream.CopyTo(dest);
            }
        } else {
            foreach(string key in new[]{Gpd,Ext}) {
                var current=new Version(pack.Catalog[key].version);
                pack.Catalog[key].version=new Version(current.Major,current.Minor+1,0).ToString();
            }
        }
        pack.Scan(profiles,profiles.Inventory());
        Assert(pack.Pending==2);
        foreach(bool ru in new[]{true,false}) {
            Lang.Russian=ru;
            using(var view=new UpdateWindow(pack,"Flight group"){Opacity=0}) {
                view.Show();Application.DoEvents();
                Assert(((DataGridView)view.Controls["updates"]).Rows.Count==5);
                using(var image=new System.Drawing.Bitmap(view.Width,view.Height)) {
                    view.DrawToBitmap(image,new System.Drawing.Rectangle(0,0,view.Width,view.Height));
                    image.Save(Path.Combine(Path.GetTempPath(),"opencode",ru?"updates-ru.png":"updates.png"));
                }
                ((Button)view.Controls["updateAll"]).PerformClick();
                Assert(view.Selection.Count==2 && view.Selection.Contains(Gpd) && view.Selection.Contains(Ext));
            }
        }
        plan=pack.Plan(new[]{Ext});
        Assert(plan.SetEquals(new[]{Ext}));
        string before=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(root,Personal[0])));
        pack.Prepare(plan,false);
        pack.Install(root,false,true);
        Assert(Convert.ToBase64String(File.ReadAllBytes(Path.Combine(root,Personal[0])))==before);
        pack.CheckCatalog(false);
        pack.Scan(profiles,profiles.Inventory());
        Assert(pack.Rows[Ext].State=="Up to date");
        profiles.SetMod(profiles.Inventory()[Hotas],false);
        pack.Catalog[Ext].version="0.1.0";
        pack.Scan(profiles,profiles.Inventory());
        Assert(pack.Rows[Ext].State=="Newer local build" && pack.Rows[Hotas].State=="Enable first");
        Assert(pack.Plan(new[]{Ext,Hotas},true).Count==0);
        pack.CheckCatalog(false);
        var shared=pack.ReadShared(null);
        Assert(shared.mods.Length==10);
        string priorName=profiles.Active;
        profiles.ImportPack("Flight",shared,pack);
        Assert(profiles.Active==priorName && !File.Exists(Path.Combine(profiles.Plugins,"LoadoutCamera.dll")));
        var saved=profiles.DescribePacks(false).Find(x=>x.Name=="Flight");
        Assert(saved.Mods.Count==9 && saved.Mods.Contains(Camera) && saved.Mods.Contains(Vibration));
        System.Collections.Generic.List<string> skipped;
        string list=pack.Export(saved,out skipped);
        Assert(skipped.Count==0 && !list.Contains("http") && !list.Contains(root));
        string file=Path.Combine(root,"pack.json");
        File.WriteAllText(file,list);
        Assert(pack.ReadShared(file).mods.Length==9);
        File.WriteAllText(file,list.Replace(Camera,"../../other.dll"));
        ExpectRefusal(()=>pack.ReadShared(file));
        ExpectRefusal(()=>profiles.ImportPack("Flight",shared,pack));
        profiles.Switch("Flight");
        pack.Scan(profiles,profiles.Inventory());
        Assert(pack.Rows[Camera].Installed=="1.5.1" && pack.Rows[Vibration].State=="Up to date");
        Assert(Convert.ToBase64String(File.ReadAllBytes(Path.Combine(root,Personal[0])))==Convert.ToBase64String(pack.Files["Profiles/Aryx/NO-GPD.dll"]));
        profiles.Switch(priorName);
        Assert(RepositoryName("https://github.com/example/plugin/releases/latest")=="example/plugin");
        ExpectRefusal(()=>RepositoryName("https://github.com.example.com/repo/mod"));
        ExpectRefusal(()=>RepositoryName("https://github.com/user/../mod"));
        ExpectRefusal(()=>pack.PluginRelease("dunlun/NO-HOTAS"));
        var sample=new SampleRepo();
        sample.CheckCatalog(false);
        var release=sample.PluginRelease("example/plugin");
        Assert(release.assets.Length==1 && release.assets[0].name=="LoadoutCamera.dll");
        using(var dialog=new GitHubImport(profiles){Opacity=0}) {
            dialog.Show();Application.DoEvents();
            using(var image=new System.Drawing.Bitmap(dialog.Width,dialog.Height)) {
                dialog.DrawToBitmap(image,new System.Drawing.Rectangle(0,0,dialog.Width,dialog.Height));
                image.Save(Path.Combine(Path.GetTempPath(),"opencode","github-import.png"));
            }
        }
        Console.WriteLine("GitHub repository validation and release asset filtering passed");
        Console.WriteLine("Shared preset, isolated GitHub downloads, export and unsafe import rejection passed");
        Console.WriteLine("Individual updates, update all, dependency planning, source checks and downgrade protection passed");
    }
    static void ExpectRefusal(Action action) {
        try {action();} catch(IOException) {return;}
        throw new Exception("Expected protected profile operation to be refused");
    }
    static void CheckManager(string root) {
        Directory.CreateDirectory(Path.Combine(root,"NuclearOption_Data"));
        File.WriteAllText(Path.Combine(root,"NuclearOption.exe"),"stub");
        var profiles=new Profiles(root,delegate{});
        profiles.Rename(Profiles.Original,"Flight group");
        profiles.Save(17);
        Directory.CreateDirectory(profiles.Plugins);
        string dll=Path.Combine(profiles.Plugins,"LoadoutCamera.dll");
        File.WriteAllText(dll,"original");
        Directory.CreateDirectory(Path.Combine(profiles.Plugins,"NO-HOTAS"));
        File.WriteAllText(Path.Combine(profiles.Plugins,"NO-HOTAS","NoHotas.dll"),"test");
        profiles.Create("Vanilla",false,0);
        profiles.Create("Alpha",true,17);
        profiles.Rename("Alpha","ALPHA");
        profiles.Rename("Flight group","Training");
        profiles=new Profiles(root,delegate{});
        Assert(profiles.Active=="Training" && profiles.Selection(0)==17 && File.ReadAllText(dll)=="original");
        ExpectRefusal(()=>profiles.Rename("Training","vanilla"));
        ExpectRefusal(()=>profiles.Rename("Training","../test"));
        ExpectRefusal(()=>profiles.DeletePack("Training"));
        profiles.SortPacks(1);
        Assert(String.Join(",",profiles.DisplayNames())=="ALPHA,Training,Vanilla");
        profiles.SortPacks(2);
        Assert(String.Join(",",profiles.DisplayNames())=="Vanilla,Training,ALPHA");
        profiles.Reorder("Training",-1);
        profiles=new Profiles(root,delegate{});
        Assert(profiles.SortMode==0 && profiles.DisplayNames()[0]=="Training");
        profiles.SortPacks(1);
        profiles.SortPacks(0);
        Assert(profiles.DisplayNames()[0]=="Training");
        profiles.Switch("Vanilla");
        profiles.CreateFrom("Solo","Training",0);
        Assert(!File.Exists(dll));
        profiles.DeletePack("Training");
        var deleted=profiles.DescribePacks(true);
        Assert(deleted.Count==1 && deleted[0].Name=="Training" && deleted[0].Mods.Count==2);
        ExpectRefusal(()=>profiles.RestorePack(deleted[0].TrashId,"Solo"));
        ExpectRefusal(()=>profiles.RestorePack("../0_Training","Test"));
        profiles.RestorePack(deleted[0].TrashId,"Restored");
        Assert(profiles.DescribePacks(true).Count==0 && profiles.Active=="Vanilla");
        profiles.Switch("Solo");
        Assert(profiles.Selection(0)==17);
        File.WriteAllText(dll,"edited copy");
        profiles.Switch("Restored");
        Assert(File.ReadAllText(dll)=="original");
        var store=Path.Combine(root,"NO-ModInstaller-profiles");
        File.WriteAllText(Path.Combine(store,"rename.txt"),"Restored\r\nMultiplayer");
        Directory.Move(Path.Combine(store,"Restored"),Path.Combine(store,".renaming"));
        profiles=new Profiles(root,delegate{});
        Assert(profiles.Active=="Multiplayer" && profiles.Selection(0)==17);
        ExpectRefusal(()=>new Profiles(root,delegate{throw new IOException("Game open");}).DeletePack("Vanilla"));
        profiles.Create("Испытания",false,0);
        profiles.DeletePack("ALPHA");
        foreach(bool russian in new[]{false,true}) {
            Lang.Russian=russian;
            using(var manager=new PackManager(profiles,17){Opacity=0,ShowInTaskbar=false}) {
                manager.Show();
                manager.ClientSize=russian?new System.Drawing.Size(740,466):new System.Drawing.Size(860,554);
                Application.DoEvents();
                var list=(ListBox)manager.Controls["modpacks"];
                var remove=(Button)manager.Controls["Delete"];
                var trash=(Button)manager.Controls["Deleted"];
                Assert(list.Items.Count==4 && !remove.Enabled && ((ListBox)manager.Controls["enabledMods"]).Items.Count==2);
                using(var bitmap=new System.Drawing.Bitmap(manager.Width,manager.Height)) {
                    manager.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,manager.Width,manager.Height));
                    bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode",russian?"packs-ru.png":"packs-en.png"));
                }
                list.SelectedIndex=list.SelectedIndex==0?1:0;
                Assert(remove.Enabled);
                trash.PerformClick();
                Assert(list.Items.Count==1 && !remove.Enabled && manager.Controls["Switch modpack"].Text==Lang.Text("Restore"));
                trash.PerformClick();
                Assert(list.Items.Count==4);
                var order=(ComboBox)manager.Controls["order"];
                order.SelectedIndex=1;
                while(!manager.Enabled) {Application.DoEvents();System.Threading.Thread.Sleep(10);}
                Assert(profiles.SortMode==1 && manager.Changed);
                order.SelectedIndex=0;
                while(!manager.Enabled) {Application.DoEvents();System.Threading.Thread.Sleep(10);}
                Assert(profiles.SortMode==0);
            }
        }
        Lang.Russian=false;
        Console.WriteLine("Manager: ordering, active rename and recovery, cloning, protected deletion, restore, ENG and RUS passed");
    }
    static void CheckWindow(Launcher ui,int width,int height,int columns,string preview) {
        ui.ClientSize=new System.Drawing.Size(width,height);
        Application.DoEvents();
        var grid=(ModGrid)ui.Controls.Find("localMods",true)[0];
        if(grid.Columns!=columns || grid.HorizontalScroll.Visible)
            throw new Exception("Size "+ui.ClientSize+" grid "+grid.Size+" columns "+grid.Columns+" expected "+columns+" horizontal "+grid.HorizontalScroll.Visible+" client "+grid.ClientSize+" display "+grid.DisplayRectangle+" first "+grid.Controls[0].Bounds+" last "+grid.Controls[grid.Count-1].Bounds);
        foreach(Control item in ui.Controls) {
            if(!ui.ClientRectangle.Contains(item.Bounds)) throw new Exception("Out of bounds: "+item.Text);
            foreach(Control other in ui.Controls)
                if(item!=other && item.Bounds.IntersectsWith(other.Bounds))
                    throw new Exception("Overlap: "+item.Text+" and "+other.Text);
        }
        if(preview!=null) using(var bitmap=new System.Drawing.Bitmap(ui.Width,ui.Height)) {
            ui.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,ui.Width,ui.Height));
            bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode",preview));
        }
    }
    static void CheckGrid(Form window,int visible) {
        var grid=(ModGrid)window.Controls.Find("localMods",true)[0];
        Assert(grid.Count>=28 && grid.VerticalScroll.Visible && !grid.HorizontalScroll.Visible);
        var seen=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(Control item in grid.Controls) Assert(seen.Add(item.AccessibleName));
        Assert(seen.Contains("CNO-EVIL") && seen.Contains("NO-HOTAS") && seen.Contains("Frame Generation") && seen.Contains("mine"));
        Assert(grid.Controls[visible-1].Bottom<=grid.ClientSize.Height && grid.Controls[visible].Top>=grid.ClientSize.Height);
        var last=grid.Controls[grid.Count-1];
        grid.ScrollControlIntoView(last);
        Assert(last.Bottom<=grid.ClientSize.Height && last.Top>=0);
        grid.AutoScrollPosition=System.Drawing.Point.Empty;
    }
    static void CheckLauncherSwap(string root) {
        var feed=new Pack{Version="1.5.0"};
        var file=new Asset{name="NO-ModInstaller.exe",size=123,digest="sha256:"+new string('a',64)};
        var release=new Release{tag_name="v1.5.0",assets=new[]{file}};
        Assert(feed.NewerLauncher(release)==null);
        release.tag_name="v1.4.9";
        Assert(feed.NewerLauncher(release)==null);
        release.tag_name="v1.10.0";
        Assert(feed.NewerLauncher(release)==release);
        foreach(Action change in new Action[]{()=>release.prerelease=true,
            ()=>{release.prerelease=false;file.digest=null;},
            ()=>{file.digest="sha256:"+new string('a',64);file.name="other.exe";},
            ()=>release.tag_name="v2.0.0-beta"}) {
            change();
            try { feed.NewerLauncher(release); throw new Exception("Invalid update accepted"); }
            catch(InvalidDataException) {}
        }
        string target=Path.Combine(root,"Test launcher 123.exe"),source=target+".test";
        File.WriteAllText(target,"old");
        File.WriteAllText(source,"new");
        try { LauncherSwap.Replace(source,target,"rollback",()=>{throw new IOException();}); }
        catch(IOException) {}
        Assert(File.ReadAllText(target)=="old");
        File.Copy(Application.ExecutablePath,target,true);
        File.AppendAllText(target,"old build");
        using(var proc=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target,"--test-parent"){UseShellExecute=false})) {
            Assert(proc.WaitForExit(20000) && proc.ExitCode==0);
        }
        for(int i=0;i<200 && !File.Exists(target+".done");i++) System.Threading.Thread.Sleep(50);
        Assert(File.Exists(target+".done"));
        Assert(new FileInfo(target).Length==new FileInfo(Application.ExecutablePath).Length);
        Assert(Directory.GetFiles(root,"*.bak").Length==0 && Directory.GetFiles(root,"*.exe.*.exe").Length==0);
        Console.WriteLine("Launcher release validation, failed restart rollback and live process swap passed");
    }
    [STAThread] static void Main(string[] args) {
        if(LauncherSwap.Handle(args)) return;
        if(args.Length>0 && args[0]=="--test-parent") {
            var bytes=File.ReadAllBytes(Application.ExecutablePath);
            using(var data=new MemoryStream(bytes,0,bytes.Length-"old build".Length))
                LauncherSwap.Start(data,"v"+new Pack().Version,"test path");
            return;
        }
        if(args.Length>0 && args[0]=="--updated") {
            Assert(Environment.GetEnvironmentVariable("NO_UPDATE_FOLDER")=="test path");
            File.WriteAllText(Application.ExecutablePath+".done","OK");
            return;
        }
        string inspect=Environment.GetEnvironmentVariable("NO_INSPECT");
        if(!String.IsNullOrEmpty(inspect)) {
            var actual=new Profiles(inspect,delegate{throw new IOException("Read-only scan");});
            Console.WriteLine("Active: "+actual.Active);
            foreach(var pair in actual.Inventory()) Console.WriteLine(pair.Key+" / "+(actual.IsOn(pair.Value)?"active":"available"));
            var check=new Pack();
            check.CheckCatalog(false);
            check.Scan(actual,actual.Inventory());
            foreach(var r in check.Rows.Values) Console.WriteLine(r.Name+" "+r.Installed+" / "+r.State);
        }
        var root=Path.Combine(Path.GetTempPath(),"opencode",Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(root,"NuclearOption_Data"));
        try {
            File.WriteAllText(Path.Combine(root,"NuclearOption.exe"),"stub");
            CheckLauncherSwap(root);
            CheckManager(Path.Combine(root,"management"));
            CheckUpdates(Path.Combine(root,"updates"));
            var p=new Tests();
            p.Refresh();
            Assert(p.Warning=="");
            Console.WriteLine(p.Install(root,true,true));
            Assert(File.Exists(Path.Combine(root,Core)));
            foreach(var file in Personal) Assert(File.Exists(Path.Combine(root,file)));
            Assert(p.Install(root,true,true).Contains("up to date"));
            string gpd=Path.Combine(root,Personal[0]);
            File.WriteAllText(gpd,"old");
            p.Install(root,false,true);
            Assert(File.ReadAllText(gpd)=="old");
            p.Install(root,true,true);
            Assert(File.ReadAllText(Directory.GetFiles(root,"NO-GPD.dll.bak",SearchOption.AllDirectories)[0])=="old");
            string evil=Path.Combine(root,Evil);
            File.WriteAllText(gpd,"before");
            File.Delete(evil);
            Directory.CreateDirectory(evil);
            bool blocked=false;
            try { p.Install(root,true,true); } catch(IOException) { blocked=true; }
            Assert(blocked && File.ReadAllText(gpd)=="before");
            Directory.Delete(evil);
            p.Install(root,true,true);
            Console.WriteLine("Rollback passed");
            var all=new Tests();
            all.Refresh(true,false,true);
            Console.WriteLine("Aryx "+all.Aryx+", Blueprinter "+all.Blue+", graphics "+all.Frame);
            string old=Path.Combine(root,Plugins+"Blueprinter_0.0.1.dll");
            File.WriteAllText(old,"old");
            all.Install(root,true,true);
            Assert(!File.Exists(old) && Directory.GetFiles(root,"Blueprinter_*.dll.bak",SearchOption.AllDirectories).Length==1);
            Assert(File.Exists(Path.Combine(root,Plugins+"Blueprinter_"+all.Blue+".dll")));
            Assert(File.Exists(Path.Combine(root,Plugins+"AryxWeaponsPack_"+all.Aryx+".dll")));
            Assert(Convert.ToBase64String(File.ReadAllBytes(gpd))==Convert.ToBase64String(all.Files["Profiles/Aryx/NO-GPD.dll"]));
            Assert(all.Install(root,true,true).Contains("up to date"));
            all.ExtractGraphics(Path.Combine(root,"extract"));
            Assert(File.Exists(Path.Combine(root,"extract","Setup.cmd")));
            var library=new Profiles(root,delegate{});
            string cfg=Path.Combine(root,"BepInEx","config","pilot.cfg");
            Directory.CreateDirectory(Path.GetDirectoryName(cfg));
            File.WriteAllText(cfg,"original");
            library.Save(3);
            string ext=Path.Combine(root,Personal[1]);
            File.WriteAllText(ext,"local version");
            all.Install(root,true,true,true);
            Assert(File.ReadAllText(ext)=="local version");
            all.Install(root,true,true);
            string hotas=Path.Combine(library.Plugins,"NO-HOTAS");
            string frame=Path.Combine(library.Plugins,"NuclearOptionDLSS");
            string patch=Path.Combine(root,"BepInEx","patchers","NuclearOptionDLSS");
            Directory.CreateDirectory(hotas);
            Directory.CreateDirectory(Path.Combine(frame,"Runtime"));
            Directory.CreateDirectory(patch);
            File.WriteAllText(Path.Combine(hotas,"NoHotas.dll"),"original");
            File.WriteAllText(Path.Combine(frame,"NuclearOptionDLSS.dll"),"test");
            File.WriteAllText(Path.Combine(frame,"Runtime","library.dll"),"native");
            File.WriteAllText(Path.Combine(patch,"preloader.dll"),"patch");
            File.WriteAllText(Path.Combine(library.Plugins,"LoadoutCamera.dll"),"camera");
            File.WriteAllText(Path.Combine(library.Plugins,"InputDeviceLock.dll"),"input");
            File.WriteAllText(Path.Combine(library.Plugins,"Pauel3312.NOControllerVibration.dll"),"vibration");
            Assert(library.Inventory().Count==10);
            library.Create("Custom",false,3);
            library.Switch("Custom");
            Assert(!File.Exists(gpd) && !File.Exists(cfg) && library.Selection(0)==128);
            var discovered=library.Inventory();
            Assert(discovered.Count==10 && !library.IsOn(discovered["NO-HOTAS"]));
            library.EnableWithDependency(discovered["Aryx Weapons Pack"],discovered["Blueprinter"]);
            Assert(library.IsOn(discovered["Blueprinter"]) && library.IsOn(discovered["Aryx Weapons Pack"]));
            library.SetMod(library.Inventory()["Aryx Weapons Pack"],false);
            library.SetMod(library.Inventory()["Blueprinter"],false);
            library.SetMod(discovered["NO-HOTAS"],true);
            library.SetMod(discovered["Loadout Camera"],true);
            library.SetMod(discovered["Frame Generation"],true);
            Assert(File.Exists(Path.Combine(patch,"preloader.dll")) && File.Exists(Path.Combine(frame,"Runtime","library.dll")));
            library.SetMod(library.Inventory()["Frame Generation"],false);
            Assert(!Directory.Exists(patch) && !Directory.Exists(frame));
            library.SetMod(library.Inventory()["Frame Generation"],true);
            Assert(Directory.Exists(patch) && Directory.Exists(frame));
            File.WriteAllText(Path.Combine(hotas,"NoHotas.dll"),"modified");
            library.SetMod(library.Inventory()["NO-HOTAS"],false);
            library.SetMod(library.Inventory()["NO-HOTAS"],true);
            Assert(File.ReadAllText(Path.Combine(hotas,"NoHotas.dll"))=="modified");
            using(var preview=new Launcher(false){Opacity=0,ShowInTaskbar=false}) {
                foreach(Control c in preview.Controls) if(c is FolderPath) c.Text=root;
                preview.Show();
                Application.DoEvents();
                while(!preview.Enabled) {Application.DoEvents(); System.Threading.Thread.Sleep(10);}
                var grid=(ModGrid)preview.Controls.Find("localMods",true)[0];
                Assert(grid.Count==10 && !grid.VerticalScroll.Visible);
                foreach(Control c in preview.Controls) if(c is FolderPath) c.Text=@"D:\SteamLibrary\steamapps\common\Nuclear Option";
                using(var bitmap=new System.Drawing.Bitmap(preview.Width,preview.Height)) {
                    preview.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,preview.Width,preview.Height));
                    bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode","no-unified.png"));
                }
            }
            var custom=new Tests();
            custom.Refresh(evil:false);
            custom.Install(root,false,false);
            Assert(!File.Exists(evil) && !File.Exists(gpd));
            string local=Path.Combine(root,"mine.dll");
            File.WriteAllText(local,"my plugin");
            var mine=library.Import(local);
            Assert(!library.IsOn(mine));
            library.SetMod(mine,true);
            string installed=Path.Combine(library.Plugins,mine.Folder,"mine.dll");
            Assert(File.ReadAllText(installed)=="my plugin");
            bool duplicate=false;
            try {library.Import(local);} catch(IOException){duplicate=true;}
            Assert(duplicate);
            string archive=Path.Combine(root,"extra.zip");
            using(var zip=new ZipArchive(File.Create(archive),ZipArchiveMode.Create)) {
                using(var writer=new StreamWriter(zip.CreateEntry("BepInEx/plugins/Extra/mod.dll").Open())) writer.Write("mod");
                zip.CreateEntry("BepInEx/plugins/Extra/assets.json");
                zip.CreateEntry("README.md");
            }
            var extra=library.Import(archive);
            library.SetMod(extra,true);
            string assets=Path.Combine(library.Plugins,extra.Folder,"Extra","assets.json");
            Assert(File.Exists(assets));
            File.WriteAllText(assets,"changed");
            library.SetMod(extra,false);
            Assert(!File.Exists(assets));
            library.SetMod(extra,true);
            Assert(File.ReadAllText(assets)=="changed");
            string bad=Path.Combine(root,"bad.zip");
            using(var zip=new ZipArchive(File.Create(bad),ZipArchiveMode.Create)) zip.CreateEntry("../escape.dll");
            bool rejected=false;
            try {library.Import(bad);} catch(IOException) {rejected=true;}
            Assert(rejected && library.Mods().Count==2);
            string clash=Path.Combine(root,"CNOEVIL.dll");
            File.WriteAllText(clash,"custom");
            var imported=library.Import(clash);
            library.SetMod(imported,true);
            bool conflict=false;
            try {p.Install(root,true,true);} catch(IOException) {conflict=true;}
            Assert(conflict && !File.Exists(evil));
            library.SetMod(imported,false);
            File.WriteAllText(cfg,"mine");
            library.Create("Copy",true,128);
            library.Switch("Copy");
            Assert(File.ReadAllText(cfg)=="mine");
            File.WriteAllText(cfg,"copy");
            library=new Profiles(root,delegate{});
            Assert(library.Active=="Copy" && library.IsOn(mine) && library.IsOn(extra));
            library.SetMod(mine,false);
            Assert(!library.IsOn(mine));
            library.Switch(Profiles.Original);
            Assert(File.ReadAllText(Path.Combine(hotas,"NoHotas.dll"))=="original");
            Assert(File.ReadAllText(cfg)=="original" && File.Exists(gpd) && !library.IsOn(mine));
            Assert(library.Selection(0)==3);
            library.Switch("Custom");
            Assert(File.ReadAllText(cfg)=="mine" && File.Exists(installed));
            string store=Path.Combine(root,"NO-ModInstaller-profiles");
            File.WriteAllText(Path.Combine(store,"switch.txt"),"Custom\r\nCopy");
            Directory.Move(library.Plugins,Path.Combine(store,"Custom","plugins"));
            Directory.Move(Path.Combine(store,"Copy","plugins"),library.Plugins);
            library=new Profiles(root,delegate{});
            Assert(library.Active=="Custom" && !File.Exists(Path.Combine(store,"switch.txt")));
            library.Switch("Copy");
            Assert(File.ReadAllText(cfg)=="copy" && !library.IsOn(mine) && library.IsOn(extra));
            for(int i=1;i<=20;i++) {
                string example=Path.Combine(root,"Test plugin "+i.ToString("00")+".dll");
                File.WriteAllText(example,"test");
                var sample=library.Import(example);
                if(i%3==1) library.SetMod(sample,true);
            }
            Console.WriteLine("DLL and ZIP import, duplicate and traversal rejection, per-pack enable/disable passed");
            bool invalid=false;
            try {library.Create("..",false,0);} catch(IOException){invalid=true;}
            Assert(invalid);
            Console.WriteLine("Profile creation, clone, local DLLs, switching and interrupted switch recovery passed");
            using(var welcome=new QuickGuide(true){Opacity=0,ShowInTaskbar=false}) {
                welcome.Show();
                var eng=(Button)welcome.Controls.Find("eng",true)[0];
                var rus=(Button)welcome.Controls.Find("rus",true)[0];
                var done=(Button)welcome.Controls.Find("done",true)[0];
                var back=(Button)welcome.Controls.Find("back",true)[0];
                Assert(eng.Visible && rus.Visible && !done.Visible);
                rus.PerformClick();
                Assert(welcome.Russian && !eng.Visible && done.Visible && done.Text=="Открыть установщик");
                using(var bitmap=new System.Drawing.Bitmap(welcome.Width,welcome.Height)) {
                    welcome.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,welcome.Width,welcome.Height));
                    bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode","no-guide-ru.png"));
                }
                back.PerformClick();
                Assert(eng.Visible && !done.Visible);
                eng.PerformClick();
                Assert(!welcome.Russian && done.Text=="Open launcher");
                done.PerformClick();
                Assert(welcome.DialogResult==DialogResult.OK);
            }
            using(var help=new QuickGuide(false){Opacity=0,ShowInTaskbar=false}) {
                help.Show();
                Assert(!help.Controls.Find("eng",true)[0].Visible && help.Controls.Find("done",true)[0].Visible);
                Console.WriteLine("Language choice, Russian and English guides, back and reopen passed");
            }
            using(var ui=new TestWindow()) {
                foreach(Control c in ui.Controls) if(c is FolderPath) {
                    Console.WriteLine("Steam detection: "+c.Text);
                    c.Text=root;
                }
                ui.StartPosition=FormStartPosition.Manual;
                ui.Location=new System.Drawing.Point(-20000,-20000);
                ui.ShowInTaskbar=false;
                ui.Show();
                Application.DoEvents();
                while(!ui.Enabled) {Application.DoEvents(); System.Threading.Thread.Sleep(10);}
                Assert(ui.Controls.Find("activeProfile",false)[0].Text=="Copy");
                CheckGrid(ui,14);
                var language=(ComboBox)ui.Controls.Find("language",false)[0];
                language.SelectedIndex=1;
                CheckGrid(ui,14);
                Assert(ui.Enabled && Lang.Russian && Lang.Profile(Profiles.Original)=="Исходная сборка");
                Assert(ui.Controls.Find("activeProfile",false)[0].Text=="Copy");
                bool localized=false;
                foreach(Control c in ui.Controls) if(c.Text=="BepInEx установлен") localized=true;
                Assert(localized);
                CheckWindow(ui,800,564,1,"no-small.png");
                CheckWindow(ui,960,648,1,null);
                CheckWindow(ui,1020,668,2,null);
                using(var bitmap=new System.Drawing.Bitmap(ui.Width,ui.Height)) {
                    ui.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,ui.Width,ui.Height));
                    bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode","no-modinstaller-preview.png"));
                }
                language.SelectedIndex=0;
                CheckGrid(ui,14);
                Console.WriteLine("Local grid with saved and imported plugins passed in ENG and RUS");
                Assert(!Lang.Russian && ui.Enabled && new Profiles(root,delegate{}).Active=="Copy");
                // Use a sample display path for the preview instead of a personal temp directory.
                foreach(Control c in ui.Controls) if(c is FolderPath) c.Text=@"D:\SteamLibrary\steamapps\common\Nuclear Option";
                CheckWindow(ui,1440,840,3,"no-wide.png");
                CheckWindow(ui,1920,1080,5,null);
                CheckWindow(ui,1020,668,2,null);
                var previous=ui.Bounds;
                var full=(Button)ui.Controls.Find("fullScreen",false)[0];
                ui.Opacity=0;
                full.PerformClick();
                Assert(ui.FormBorderStyle==FormBorderStyle.None && ui.Bounds==Screen.FromControl(ui).Bounds);
                full.PerformClick();
                Assert(ui.FormBorderStyle==FormBorderStyle.Sizable && ui.Size==previous.Size);
                ui.WindowState=FormWindowState.Maximized;
                Application.DoEvents();
                Assert(ui.Press(Keys.F11) && ui.FormBorderStyle==FormBorderStyle.None);
                Assert(ui.Press(Keys.Escape) && ui.WindowState==FormWindowState.Maximized);
                ui.WindowState=FormWindowState.Normal;
                Application.DoEvents();
                Assert(ui.Size==previous.Size && ui.FormBorderStyle==FormBorderStyle.Sizable);
                CheckGrid(ui,14);
                Console.WriteLine("Window resizing, adaptive columns, fullscreen and restore passed");
                using(var bitmap=new System.Drawing.Bitmap(ui.Width,ui.Height)) {
                    ui.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,ui.Width,ui.Height));
                    bitmap.Save(Path.Combine(Path.GetTempPath(),"opencode","no-modinstaller-en.png"));
                }
                Console.WriteLine("ENG / RUS switching passed");
            }
            Console.WriteLine("PASS");
        } finally { Directory.Delete(root,true); }
    }
}
