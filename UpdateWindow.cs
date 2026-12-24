using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

sealed class UpdateWindow : Form {
    public readonly List<string> Selection=new List<string>();
    readonly DataGridView table=new DataGridView();
    readonly Label detail=new Label();
    public int GraphicsMode {get;private set;}
    public UpdateWindow(Pack pack,string active,bool browse=false) {
        Text="NO-ModInstaller  /  "+Lang.Text(browse?"Browse catalog":"Check updates");
        Font=new Font("Segoe UI",10); Theme.Window(this);
        StartPosition=FormStartPosition.CenterParent; ShowInTaskbar=false;
        MinimumSize=SizeFromClientSize(new Size(770,430));
        ClientSize=new Size(918,542);
        var title=new Label{Text=browse?Lang.Text("Browse catalog"):Lang.Text("Updates available: {0}",pack.Pending),Font=new Font("Segoe UI Semibold",16)};
        var profile=new Label{Text=Lang.Text("Active pack: {0}",Lang.Profile(active)),AutoEllipsis=true,
            TextAlign=ContentAlignment.MiddleRight,ForeColor=Theme.Muted};
        title.SetBounds(18,16,344,39);profile.SetBounds(370,16,524,39);
        profile.Anchor=AnchorStyles.Top|AnchorStyles.Right|AnchorStyles.Left;
        table.SetBounds(20,68,878,338); table.Name="updates";
        table.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        table.AllowUserToAddRows=table.AllowUserToDeleteRows=table.AllowUserToResizeRows=false;
        table.ReadOnly=true; table.MultiSelect=false; table.RowHeadersVisible=false;
        table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        table.BorderStyle=BorderStyle.None; table.BackgroundColor=Theme.Card;
        table.GridColor=Theme.Edge; table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
        table.EnableHeadersVisualStyles=false; table.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        table.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        table.ColumnHeadersHeight=36;table.RowTemplate.Height=30;
        table.DefaultCellStyle=new DataGridViewCellStyle{BackColor=Theme.Card,ForeColor=Theme.White,
            SelectionBackColor=Theme.Tint,SelectionForeColor=Theme.White,Padding=new Padding(6,0,2,0),Font=Font};
        table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle(table.DefaultCellStyle){BackColor=Theme.Field,
            ForeColor=Theme.Muted,SelectionBackColor=Theme.Field};
        table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        string[] labels={"Mod","Installed","Latest","Status",""};
        int[] weights={26,16,13,28,17};
        for(int i=0;i<labels.Length;i++) {
            var column=new DataGridViewTextBoxColumn{HeaderText=Lang.Text(labels[i]),FillWeight=weights[i],
                SortMode=DataGridViewColumnSortMode.NotSortable};
            table.Columns.Add(column);
        }
        foreach(var r in pack.Rows.Values) {
            if(browse?r.Entry==null:r.State=="Not installed" || r.State=="Enable first" || (r.Name==Pack.Graphics && r.Installed==null)) continue;
            int index=table.Rows.Add(r.Name,r.Installed??"—",r.Entry==null?"—":r.Entry.version,Lang.Text(r.State),"");
            var row=table.Rows[index];row.Tag=r;
            if(r.Update) row.Cells[3].Style.ForeColor=Theme.Mint;
            if(!r.CanApply && !(browse && r.Name==Pack.Graphics && r.State=="Graphics setup")) continue;
            row.Cells[4]=new DataGridViewButtonCell{FlatStyle=FlatStyle.Flat,Value=Lang.Text(r.Name==Pack.Graphics?"Setup":r.Update?"Update":"Install")};
            row.Cells[4].Style=new DataGridViewCellStyle{BackColor=Theme.Tint,ForeColor=Theme.Mint,
                SelectionBackColor=Theme.Tint,SelectionForeColor=Theme.Mint,Padding=new Padding(3)};
        }
        table.CellContentClick+=delegate(object sender,DataGridViewCellEventArgs e) {
            if(e.ColumnIndex!=4 || e.RowIndex<0) return;
            var row=(Pack.Row)table.Rows[e.RowIndex].Tag;
            if(row.Name==Pack.Graphics && browse && row.State=="Graphics setup") {
                var menu=new ContextMenuStrip();
                menu.Items.Add(Lang.Text("FSR only"),null,delegate {GraphicsMode=1;DialogResult=DialogResult.OK;});
                menu.Items.Add(Lang.Text("DLSS + FSR (downloads NVIDIA files)"),null,delegate {GraphicsMode=2;DialogResult=DialogResult.OK;});
                menu.Closed+=delegate {menu.Dispose();};
                var cell=table.GetCellDisplayRectangle(4,e.RowIndex,true);
                menu.Show(table,new Point(cell.Left,cell.Bottom));
                return;
            }
            if(row.CanApply) {Selection.Add(row.Name);DialogResult=DialogResult.OK;}
        };
        detail.SetBounds(20,415,878,53);detail.ForeColor=Theme.Muted;
        detail.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        EventHandler describe=delegate {
            if(table.CurrentRow==null) return;
            var row=(Pack.Row)table.CurrentRow.Tag;
            detail.Text=row.Entry==null?Lang.Text("Local only"):row.Entry.LocalizedDescription+"   /   BepInEx 5"+
                (row.Entry.requires.Length==0?"":" + "+String.Join(", ",row.Entry.requires));
        };
        table.CurrentCellChanged+=describe;
        Shown+=describe;
        var close=new ModernButton{Text=Lang.Text("Close"),DialogResult=DialogResult.Cancel};
        var all=new ModernButton{Name="updateAll",Text=Lang.Text("Update all"),Fill=Theme.Mint,Enabled=pack.Pending>0,Visible=!browse};
        all.Click+=delegate {
            foreach(var r in pack.Rows.Values) if(r.Update) Selection.Add(r.Name);
            DialogResult=DialogResult.OK;
        };
        close.SetBounds(564,480,140,42);all.SetBounds(714,480,184,42);
        if(browse) close.Left=758;
        close.Anchor=all.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
        var warning=new Label{Text=Lang.Text(pack.Warning),ForeColor=Color.Wheat,Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};
        warning.SetBounds(20,480,536,49);
        Controls.AddRange(new Control[]{title,profile,table,detail,warning,close,all});
        CancelButton=close;
    }
}
