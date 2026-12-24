using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class PackManager : Form {
    readonly Profiles profiles;
    readonly Pack catalog;
    readonly ModernButton preset,export,import;
    int currentPrefs;
    bool deleted,busy,reloading;
    readonly ListBox list=new ListBox(), contents=new ListBox();
    readonly DarkList sort=new DarkList();
    readonly Label title=new Label(), detail=new Label(), summary=new Label(), note=new Label();
    readonly ModernButton trash,create,up,down,rename,duplicate,remove,activate,close;
    public bool Changed {get;private set;}
    public bool Switched {get;private set;}
    Profiles.PackInfo Selected {get{return list.SelectedItem as Profiles.PackInfo;}}

    ModernButton ButtonFor(string key,EventHandler click,string icon="") {
        var b=new ModernButton{Text=Lang.Text(key),Name=key,Glyph=icon,BackColor=Theme.Card};
        b.Click+=click; Controls.Add(b);
        return b;
    }
    public PackManager(Profiles library,int prefs,Pack source=null) {
        catalog=source??new Pack();
        if(catalog.Catalog.Count==0) catalog.CheckCatalog(false);
        profiles=library; currentPrefs=prefs;
        Text="NO-ModInstaller  /  "+Lang.Text("Manage modpacks");
        Font=new Font("Segoe UI",10); Theme.Window(this);
        StartPosition=FormStartPosition.CenterParent; ShowInTaskbar=false;
        DoubleBuffered=true; ResizeRedraw=true;
        MinimumSize=SizeFromClientSize(new Size(740,466));
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize=new Size(Math.Min(area.Width-40,860),Math.Min(area.Height-64,554));
        title.Font=new Font("Segoe UI Semibold",18);
        detail.Font=new Font("Segoe UI Semibold",14);
        detail.BackColor=summary.BackColor=Theme.Card;
        detail.AutoEllipsis=note.AutoEllipsis=true;
        note.ForeColor=Theme.Muted; summary.ForeColor=Theme.Mint;
        note.TextAlign=ContentAlignment.MiddleLeft;
        foreach(var box in new[]{list,contents}) {
            box.BorderStyle=BorderStyle.None; box.IntegralHeight=false;
            box.BackColor=Theme.Card; box.ForeColor=Theme.White;
            box.DrawMode=DrawMode.OwnerDrawFixed;
            box.DrawItem+=DrawRow;
        }
        list.Name="modpacks"; list.ItemHeight=48;
        contents.Name="enabledMods"; contents.ItemHeight=28;
        list.SelectedIndexChanged+=delegate {if(!reloading) Details();};
        list.DoubleClick+=delegate {if(activate.Enabled) activate.PerformClick();};
        sort.Name="order";
        sort.Items.AddRange(new[]{Lang.Text("Custom order"),Lang.Text("Name: A to Z"),Lang.Text("Name: Z to A")});
        sort.SelectedIndexChanged+=delegate {
            if(reloading || deleted || busy) return;
            string name=Selected==null?null:Selected.Name;
            int mode=sort.SelectedIndex;
            Run(()=>profiles.SortPacks(mode),name);
        };
        Controls.AddRange(new Control[]{title,detail,summary,note,sort,list,contents});
        trash=ButtonFor("Deleted",delegate {deleted=!deleted; Reload(null);});
        create=ButtonFor("New pack",delegate {Edit("New pack");},"add");
        create.Fill=Theme.Mint; trash.BackColor=create.BackColor=Theme.Bg;
        up=ButtonFor("↑",delegate {MoveSelected(-1);});
        down=ButtonFor("↓",delegate {MoveSelected(1);});
        up.AccessibleName=Lang.Text("Move up"); down.AccessibleName=Lang.Text("Move down");
        rename=ButtonFor("Rename",delegate {Edit("Rename");});
        duplicate=ButtonFor("Duplicate",delegate {Edit("Duplicate");});
        remove=ButtonFor("Delete",delegate {
            var item=Selected;
            if(item==null || !Confirm(Lang.Text("Move {0} to Deleted? You can restore it later.",Lang.Profile(item.Name)))) return;
            Run(()=>profiles.DeletePack(item.Name),profiles.Active);
        });
        remove.Fill=Color.FromArgb(110,45,57);
        activate=ButtonFor("Switch modpack",delegate {
            if(deleted) {Edit("Restore");return;}
            var item=Selected;
            if(item==null || !Confirm(Lang.Text("Keep the current pack and activate {0}?",Lang.Profile(item.Name)))) return;
            Run(delegate {
                profiles.Save(currentPrefs);
                profiles.Switch(item.Name);
                Switched=true;
                currentPrefs=profiles.Selection(128);
            },item.Name);
        },"switch");
        activate.Fill=Theme.Tint;
        close=ButtonFor("Close",delegate {Close();}); close.BackColor=Theme.Bg;
        preset=ButtonFor("dunlun pack",delegate {Import(true);},"packs");
        import=ButtonFor("Import pack",delegate {Import(false);});
        export=ButtonFor("Export pack",delegate {Export();});
        preset.Fill=Theme.Tint;
        preset.BackColor=import.BackColor=export.BackColor=Theme.Bg;
        CancelButton=close;
        FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
        Reload(profiles.Active);
        Resize+=delegate {Arrange();};
        Arrange();
    }
    bool Confirm(string message) {
        return MessageBox.Show(this,message,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2)==DialogResult.OK;
    }
    void MoveSelected(int delta) {
        string name=Selected.Name;
        Run(()=>profiles.Reorder(name,delta),name);
    }
    void Export() {
        try {
            System.Collections.Generic.List<string> skipped;
            string json=catalog.Export(Selected,out skipped);
            if(skipped.Count>0 && !Confirm(Lang.Text("These local mods will be omitted: {0}",String.Join(", ",skipped)))) return;
            using(var save=new SaveFileDialog{FileName=Selected.Name+".json",Filter="NO-ModInstaller (*.json)|*.json"}) {
                if(save.ShowDialog(this)==DialogResult.OK) File.WriteAllText(save.FileName,json);
            }
        } catch(Exception e) {MessageBox.Show(this,Lang.Error(e.Message),Text);}
    }
    async void Import(bool builtIn) {
        try {
            string path=null;
            if(!builtIn) using(var open=new OpenFileDialog{Filter="NO-ModInstaller (*.json)|*.json"}) {
                if(open.ShowDialog(this)!=DialogResult.OK) return;
                path=open.FileName;
            }
            var shared=catalog.ReadShared(path);
            busy=true;Enabled=false;UseWaitCursor=true;
            note.Text=Lang.Text("Checking GitHub releases...");
            try {await Task.Run(()=>catalog.CheckCatalog(true));}
            finally {busy=false;Enabled=true;UseWaitCursor=false;Details();}
            using(var preview=new PackPreview(catalog,shared,profiles.LoaderReady)) {
                if(preview.ShowDialog(this)!=DialogResult.OK) return;
                string name=preview.PackName;
                Run(()=>profiles.ImportPack(name,shared,catalog),name);
            }
        } catch(Exception e) {MessageBox.Show(this,Lang.Error(e.Message),Text);}
    }
    void Edit(string command) {
        var item=Selected;
        string initial=command=="New pack"?"":item.Name;
        using(var dialog=new Form{Text=Lang.Text(command),Font=Font,ClientSize=new Size(424,164),
            FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,
            MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}) {
            Theme.Window(dialog);
            var label=new Label{Text=Lang.Text("NEW MODPACK NAME"),ForeColor=Theme.Muted};
            var field=new TextBox{Text=initial,MaxLength=48,BackColor=Theme.Field,ForeColor=Theme.White,BorderStyle=BorderStyle.FixedSingle};
            var ok=new ModernButton{Text=Lang.Text(command),Fill=Theme.Mint,DialogResult=DialogResult.OK};
            var cancel=new ModernButton{Text=Lang.Text("Cancel"),DialogResult=DialogResult.Cancel};
            label.SetBounds(18,18,385,24); field.SetBounds(20,50,383,30);
            cancel.SetBounds(88,100,132,42); ok.SetBounds(230,100,175,42);
            dialog.Controls.AddRange(new Control[]{label,field,ok,cancel});
            dialog.AcceptButton=ok; dialog.CancelButton=cancel;
            dialog.Shown+=delegate {field.Focus();field.SelectAll();};
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            string name=field.Text.Trim();
            Run(delegate {
                switch(command) {
                    case "Restore": profiles.RestorePack(item.TrashId,name);break;
                    case "New pack": profiles.Create(name,false,128);break;
                    case "Duplicate": profiles.CreateFrom(name,item.Name,currentPrefs);break;
                    case "Rename": profiles.Rename(item.Name,name);break;
                }
            },name);
        }
    }
    async void Run(Action operation,string select) {
        if(busy) return;
        busy=true; Enabled=false; UseWaitCursor=true;
        note.Text=Lang.Text("Updating modpacks...");
        try {
            await Task.Run(operation);
            Changed=true;
            deleted=false;
            Reload(select);
        } catch(Exception e) {
            try {Reload(null);} catch(IOException) {}
            note.Text=Lang.Error(e.Message);
        } finally {busy=false; Enabled=true; UseWaitCursor=false;}
    }
    void Reload(string select) {
        reloading=true; list.BeginUpdate();
        try {
            var rows=profiles.DescribePacks(deleted);
            title.Text=Lang.Text(deleted?"Deleted":"Manage modpacks")+"  ·  "+rows.Count;
            trash.Text=Lang.Text(deleted?"Back":"Deleted");
            sort.SelectedIndex=profiles.SortMode;
            sort.Enabled=create.Enabled=!deleted;
            preset.Enabled=import.Enabled=export.Enabled=!deleted;
            list.Items.Clear();
            int index=0;
            foreach(var item in rows) {
                if(item.Name==select) index=list.Items.Count;
                list.Items.Add(item);
            }
            if(rows.Count>0) list.SelectedIndex=index;
        } finally {list.EndUpdate();reloading=false;}
        Details();
    }
    void Details() {
        var item=Selected;
        bool active=item!=null && !deleted && item.Name==profiles.Active;
        up.Enabled=!deleted && list.SelectedIndex>0;
        down.Enabled=!deleted && item!=null && list.SelectedIndex<list.Items.Count-1;
        rename.Enabled=duplicate.Enabled=!deleted && item!=null;
        remove.Enabled=!deleted && item!=null && !active;
        activate.Enabled=item!=null && !active;
        activate.Text=Lang.Text(deleted?"Restore":active?"Active":"Switch modpack");
        detail.Text=item==null?Lang.Text("No deleted modpacks"):Lang.Profile(item.Name);
        summary.Text=item==null?"":Lang.Text("Enabled mods: {0}",item.Mods.Count);
        contents.Items.Clear();
        if(item!=null) contents.Items.AddRange(item.Mods.ToArray());
        note.Text=Lang.Text(deleted?"Restoring a pack keeps the current pack active.":active?
            "Switch to another pack before deleting the active pack.":"New and duplicated packs stay inactive until you switch.");
    }
    void DrawRow(object sender,DrawItemEventArgs e) {
        var box=(ListBox)sender;
        if(e.Index<0 || e.Index>=box.Items.Count) return;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        var r=e.Bounds;
        using(var brush=new SolidBrush(selected?Theme.Tint:Theme.Card)) e.Graphics.FillRectangle(brush,r);
        var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
        r.Inflate(-9,0);
        if(box==contents) {TextRenderer.DrawText(e.Graphics,(string)box.Items[e.Index],Font,r,Theme.White,flags);return;}
        var item=(Profiles.PackInfo)box.Items[e.Index];
        r.Height=24;
        TextRenderer.DrawText(e.Graphics,Lang.Profile(item.Name),Font,r,selected?Theme.Mint:Theme.White,flags);
        r.Y+=22; r.Height=21;
        string caption=deleted?item.Deleted.ToString("g"):
            (item.Name==profiles.Active?Lang.Text("Active")+"   /   ":"")+Lang.Text("Enabled mods: {0}",item.Mods.Count);
        TextRenderer.DrawText(e.Graphics,caption,Font,r,Theme.Muted,flags);
    }
    int divider;
    void Arrange() {
        if(WindowState==FormWindowState.Minimized) return;
        int w=ClientSize.Width,h=ClientSize.Height;
        divider=Math.Max(302,w*42/100);
        int x=divider+32, inner=w-x-32, third=(inner-14)/3;
        title.SetBounds(19,15,w-355,47); trash.SetBounds(w-327,17,134,42); create.SetBounds(w-185,17,165,42);
        sort.SetBounds(32,89,divider-152,38);
        up.SetBounds(divider-114,88,40,40); down.SetBounds(divider-70,88,40,40);
        list.SetBounds(32,139,divider-62,h-265);
        detail.SetBounds(x,88,inner,34); summary.SetBounds(x,124,inner,23);
        contents.SetBounds(x,153,inner,h-380);
        rename.SetBounds(x,h-217,third,40); duplicate.SetBounds(x+third+7,h-217,third,40);
        remove.SetBounds(x+2*third+14,h-217,third,40); activate.SetBounds(x,h-169,inner,42);
        note.SetBounds(20,h-106,w-40,41);
        preset.SetBounds(20,h-57,168,42);
        import.SetBounds(196,h-57,160,42);
        export.SetBounds(364,h-57,160,42);
        close.SetBounds(w-159,h-57,139,42);
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if(divider<=0) return;
        Theme.Box(e.Graphics,20,76,divider-38,ClientSize.Height-188,12,Theme.Card,Theme.Edge);
        Theme.Box(e.Graphics,divider,76,ClientSize.Width-divider-20,ClientSize.Height-188,12,Theme.Card,Theme.Edge);
    }
}
