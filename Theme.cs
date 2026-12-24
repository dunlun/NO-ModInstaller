using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Theme {
    public static readonly Color Bg=Color.FromArgb(12,17,25), Card=Color.FromArgb(22,30,42),
        Edge=Color.FromArgb(43,56,73), Field=Color.FromArgb(14,21,31), Button=Color.FromArgb(36,49,66),
        White=Color.FromArgb(236,243,250), Muted=Color.FromArgb(165,182,202),
        Mint=Color.FromArgb(89,229,197), Tint=Color.FromArgb(24,62,63);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    public static void Window(Form f) {
        f.BackColor=Bg; f.ForeColor=White;
        f.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        f.HandleCreated+=delegate {
            int dark=1;
            if(Environment.OSVersion.Version.Major>=6) DwmSetWindowAttribute(f.Handle,20,ref dark,4);
        };
    }
    public static void Box(Graphics g,int x,int y,int w,int h,int radius,Color fill,Color edge) {
        int d=radius*2;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=new GraphicsPath())
        using(var brush=new SolidBrush(fill))
        using(var pen=new Pen(edge)) {
            path.AddArc(x,y,d,d,180,90); path.AddArc(x+w-d-1,y,d,d,270,90);
            path.AddArc(x+w-d-1,y+h-d-1,d,d,0,90); path.AddArc(x,y+h-d-1,d,d,90,90);
            path.CloseFigure(); g.FillPath(brush,path); g.DrawPath(pen,path);
        }
    }
    public static void Line(Graphics g,int x,int y,int width) {
        using(var p=new Pen(Edge)) g.DrawLine(p,x,y,x+width,y);
    }
    public static void Mark(Graphics g,int x,int y) {
        var state=g.Save();
        g.TranslateTransform(x,y); g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new SolidBrush(Mint)) {
            g.FillPolygon(b,new[]{new Point(24,0),new Point(47,39),new Point(28,30),new Point(24,14),
                new Point(20,30),new Point(1,39)});
            g.FillPolygon(b,new[]{new Point(24,26),new Point(30,43),new Point(24,40),new Point(18,43)});
        }
        g.Restore(state);
    }
    public static void Icon(Graphics g,string icon,int x,int y,Color color) {
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias; g.TranslateTransform(x,y);
        using(var p=new Pen(color,1.6f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}) {
            switch(icon) {
                case "packs":
                    g.DrawPolygon(p,new[]{new Point(1,5),new Point(9,1),new Point(17,5),new Point(9,9)});
                    foreach(int h in new[]{9,13}) g.DrawLines(p,new[]{new Point(1,h),new Point(9,h+4),new Point(17,h)});
                    break;
                case "expand":
                case "collapse":
                    for(int i=0;i<4;i++) {
                        int corner=icon=="expand"?1:6, end=7-corner;
                        g.DrawLines(p,new[]{new Point(corner,end),new Point(corner,corner),new Point(end,corner)});
                        g.TranslateTransform(18,0); g.RotateTransform(90);
                    }
                    break;
                case "play": g.DrawPolygon(p,new[]{new Point(4,2),new Point(16,9),new Point(4,16)}); break;
                case "add": g.DrawLine(p,9,2,9,16); g.DrawLine(p,2,9,16,9); break;
                case "copy": g.DrawRectangle(p,6,6,10,10);g.DrawLines(p,new[]{new Point(3,12),new Point(2,12),new Point(2,2),new Point(12,2),new Point(12,3)});break;
                case "folder": g.DrawPolygon(p,new[]{new Point(1,3),new Point(7,3),new Point(9,5),new Point(17,5),new Point(17,15),new Point(1,15)});break;
                case "install": g.DrawLine(p,9,1,9,12); g.DrawLines(p,new[]{new Point(4,7),new Point(9,12),new Point(14,7)});g.DrawLine(p,2,16,16,16);break;
                case "guide": g.DrawEllipse(p,1,1,16,16);g.DrawLine(p,9,8,9,13);g.DrawLine(p,9,5,9,5.3f);break;
                case "refresh":g.DrawArc(p,2,2,14,14,-42,290);g.DrawLines(p,new[]{new Point(10,5),new Point(15,5),new Point(15,0)});break;
                case "switch":g.DrawLines(p,new[]{new Point(1,5),new Point(16,5),new Point(12,1)});g.DrawLines(p,new[]{new Point(17,13),new Point(2,13),new Point(6,17)});break;
                case "down":g.DrawLines(p,new[]{new Point(4,7),new Point(9,12),new Point(14,7)});break;
            }
        }
        g.Restore(state);
    }
}

class FolderPath : Label {
    readonly ToolTip hint=new ToolTip();
    protected override void OnTextChanged(EventArgs e) {
        base.OnTextChanged(e); hint.SetToolTip(this,Text);
    }
    protected override void OnPaint(PaintEventArgs e) {
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.NoPrefix|
            TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.PathEllipsis);
    }
    protected override void Dispose(bool disposing) {
        if(disposing) hint.Dispose();
        base.Dispose(disposing);
    }
}

class ModernButton : Button {
    public string Glyph="";
    public Color Fill=Theme.Button;
    bool hover,pressed;
    public ModernButton() {
        Cursor=Cursors.Hand; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        Font=new Font("Segoe UI Semibold",10); DoubleBuffered=true;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e); hover=true; Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e); hover=pressed=false; Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e); pressed=true; Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e); pressed=false; Invalidate();}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics; g.Clear(BackColor);
        Color bg=!Enabled?Theme.Edge:pressed?ControlPaint.Dark(Fill,.1f):hover?ControlPaint.Light(Fill,.16f):Fill;
        Color fg=!Enabled?Theme.Muted:Fill==Theme.Mint?Theme.Bg:Fill==Theme.Tint?Theme.Mint:Theme.White;
        Theme.Box(g,1,1,Width-2,Height-2,8,bg,Focused && ShowFocusCues?Theme.Mint:bg);
        int offset=0;
        int width=TextRenderer.MeasureText(Text,Font).Width;
        if(Glyph!="" && width+30<Width) {
            offset=25;
            Theme.Icon(g,Glyph,(Width-width-offset)/2,(Height-18)/2,fg);
        }
        TextRenderer.DrawText(g,Text,Font,new Rectangle(offset,0,Width-offset,Height),fg,
            TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
}

class Toggle : CheckBox {
    bool hover;
    public Toggle() {
        BackColor=Theme.Card; Cursor=Cursors.Hand; DoubleBuffered=true;
        Font=new Font("Segoe UI Semibold",10.5f);
        SetStyle(ControlStyles.UserPaint,true);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.Clear(BackColor);
        Color track=Checked?(Enabled?Theme.Mint:Color.FromArgb(70,135,131)):Color.FromArgb(62,78,99);
        int y=(Height-20)/2;
        Theme.Box(g,2,y,36,20,9,track,Enabled && (hover || (Focused&&ShowFocusCues))?Theme.White:track);
        using(var b=new SolidBrush(Checked?Theme.Bg:Theme.White)) g.FillEllipse(b,Checked?21:5,y+3,13,13);
        var parts=Text.Split(new[]{"   /   "},StringSplitOptions.None);
        Color fg=Enabled?Theme.White:Theme.Muted;
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g,parts[0],Font,new Rectangle(48,0,Width-48,Height),fg,flags);
        if(parts.Length>1) {
            int left=60+TextRenderer.MeasureText(parts[0],Font).Width;
            TextRenderer.DrawText(g,parts[1],Parent.Font,new Rectangle(left,0,Width-left,Height),Theme.Muted,flags);
        }
    }
}

class DarkList : ComboBox {
    public DarkList() {
        DropDownStyle=ComboBoxStyle.DropDownList; DrawMode=DrawMode.OwnerDrawFixed;
        BackColor=Theme.Field; ForeColor=Theme.White; FlatStyle=FlatStyle.Flat;
        Cursor=Cursors.Hand; ItemHeight=31;
    }
    protected override void OnDrawItem(DrawItemEventArgs e) {
        if(e.Index<0) return;
        using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Theme.Tint:Theme.Field))
            e.Graphics.FillRectangle(b,e.Bounds);
        var r=e.Bounds;r.Inflate(-6,0);
        TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,r,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e); Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e); Invalidate();}
    protected override void WndProc(ref Message m) {
        const int PaintMessage=15,PrintClient=0x318,Print=0x317;
        base.WndProc(ref m);
        if(m.Msg!=PaintMessage && m.Msg!=PrintClient && m.Msg!=Print) return;
        using(var g=m.Msg==PaintMessage || m.WParam==IntPtr.Zero?CreateGraphics():Graphics.FromHdc(m.WParam)) {
            g.SetClip(ClientRectangle,CombineMode.Intersect);
            using(var brush=new SolidBrush(Name=="language"?Theme.Bg:Theme.Card)) g.FillRectangle(brush,ClientRectangle);
            Theme.Box(g,0,0,Width,Height,7,Theme.Field,Focused?Theme.Mint:Theme.Edge);
            Theme.Icon(g,"down",Width-28,(Height-18)/2,Theme.Muted);
            TextRenderer.DrawText(g,GetItemText(SelectedItem),Font,new Rectangle(9,0,Width-39,Height),ForeColor,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
    }
}
