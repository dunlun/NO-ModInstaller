using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

sealed class PackPreview : Form {
    readonly TextBox name=new TextBox{MaxLength=48,BackColor=Theme.Field,ForeColor=Theme.White};
    public string PackName {get{return name.Text.Trim();}}
    public PackPreview(Pack pack,SharedPack shared,bool ready,Action<string> openLink=null) {
        Font=new Font("Segoe UI",10);Theme.Window(this);
        Text="NO-ModInstaller  /  "+Lang.Text("Pack preview");
        StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;
        MinimumSize=SizeFromClientSize(new Size(740,466));
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize=new Size(940,614);
        var title=new Label{Text=Lang.Text("Pack preview")+"   /   "+shared.name,
            Font=new Font("Segoe UI Semibold",17),AutoEllipsis=true};
        var count=new Label{ForeColor=Theme.Mint,TextAlign=ContentAlignment.MiddleRight};
        var hint=new Label{ForeColor=Theme.Muted,Text=Lang.Text("Downloads go into a new inactive pack. Your current mods and settings stay in place.")};
        title.SetBounds(18,15,710,38);count.SetBounds(730,16,188,36);hint.SetBounds(20,58,900,31);
        title.Anchor=hint.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        count.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        var table=new DataGridView{Name="previewMods",ReadOnly=true,RowHeadersVisible=false,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
            MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
            AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,
            BackgroundColor=Theme.Card,BorderStyle=BorderStyle.None,GridColor=Theme.Edge,
            CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,EnableHeadersVisualStyles=false,
            ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,ColumnHeadersHeight=34};
        table.SetBounds(20,91,900,344);
        table.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
        table.DefaultCellStyle=new DataGridViewCellStyle{BackColor=Theme.Card,ForeColor=Theme.White,
            SelectionBackColor=Theme.Tint,SelectionForeColor=Theme.White,Font=Font,WrapMode=DataGridViewTriState.True,
            Padding=new Padding(6,5,4,5)};
        table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle(table.DefaultCellStyle){
            BackColor=Theme.Field,ForeColor=Theme.Muted,SelectionBackColor=Theme.Field};
        var labels=new[]{"Mod","Version","Description","Requires"};
        int[] widths={23,10,42,15};
        for(int i=0;i<labels.Length;i++) table.Columns.Add(new DataGridViewTextBoxColumn{
            HeaderText=Lang.Text(labels[i]),FillWeight=widths[i],SortMode=DataGridViewColumnSortMode.NotSortable});
        table.Columns.Add(new DataGridViewLinkColumn{Name="repository",HeaderText=Lang.Text("Source"),
            FillWeight=10,MinimumWidth=78,LinkColor=Theme.Mint,ActiveLinkColor=Theme.White,
            TrackVisitedState=false,LinkBehavior=LinkBehavior.AlwaysUnderline,
            SortMode=DataGridViewColumnSortMode.NotSortable});
        foreach(string key in shared.mods) {
            if(key==Pack.Graphics) continue;
            var entry=pack.Catalog[key];
            string dep=entry.requires.Length==0?"BepInEx 5":String.Join(", ",entry.requires);
            int i=table.Rows.Add(key,entry.version,entry.LocalizedDescription,dep,"GitHub");
            table.Rows[i].Cells["repository"].ToolTipText=Pack.RepositoryUrl(key);
            table.Rows[i].Tag=pack.PreviewSource(key,shared);
            table.Rows[i].Cells[1].Style.ForeColor=Theme.Mint;
        }
        table.CellContentClick+=delegate(object sender,DataGridViewCellEventArgs e) {
            if(e.RowIndex<0 || e.ColumnIndex!=table.Columns["repository"].Index) return;
            string url=Pack.RepositoryUrl((string)table.Rows[e.RowIndex].Cells[0].Value);
            try {
                if(openLink!=null) openLink(url);
                else Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
            } catch(Exception error) {MessageBox.Show(this,error.Message,Text);}
        };
        count.Text=Lang.Text("Plugins: {0}",table.Rows.Count);
        var source=new Label{ForeColor=Theme.Muted,AutoEllipsis=true};
        source.SetBounds(20,445,900,38);
        EventHandler showSource=delegate {
            source.Text=table.CurrentRow==null?"":"GitHub   /   "+table.CurrentRow.Tag;
        };
        Shown+=showSource;table.CurrentCellChanged+=showSource;
        var notice=new Label{ForeColor=Color.Wheat};
        notice.SetBounds(20,484,900,54);
        notice.Text=(!ready?Lang.Text("Install BepInEx first.")+" ":"")+
            (Array.IndexOf(shared.mods,Pack.Graphics)>=0?Lang.Text("Frame Generation is excluded. Choose it separately in Add mods.")+" ":"")+
            Lang.Text(pack.Warning);
        var label=new Label{Text=Lang.Text("NEW MODPACK NAME"),ForeColor=Theme.Muted};
        label.SetBounds(19,539,448,22);
        name.SetBounds(21,565,448,30);name.Text=shared.name;
        var cancel=new ModernButton{Text=Lang.Text("Cancel"),DialogResult=DialogResult.Cancel};
        var download=new ModernButton{Name="downloadPack",Text=Lang.Text("Download pack"),
            Glyph="install",Fill=Theme.Mint,DialogResult=DialogResult.OK};
        cancel.SetBounds(550,549,142,44);download.SetBounds(702,549,218,44);
        download.Enabled=ready && table.Rows.Count>0 && PackName.Length>0;
        name.TextChanged+=delegate {download.Enabled=ready && table.Rows.Count>0 && PackName.Length>0;};
        cancel.Anchor=download.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
        label.Anchor=name.Anchor=source.Anchor=notice.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        Controls.AddRange(new Control[]{title,count,hint,table,source,notice,label,name,cancel,download});
        CancelButton=cancel;
        ClientSize=new Size(Math.Min(940,area.Width-40),Math.Min(614,area.Height-60));
    }
}
