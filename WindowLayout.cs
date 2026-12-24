using System;
using System.Drawing;
using System.Windows.Forms;

partial class Launcher {
    Label titleLabel,subtitle,folderLabel,activeLabel,nameLabel,packNote,trustNote,graphicsLabel,installNote;
    ModernButton screenButton,helpButton,browseButton,switchButton,emptyButton,cloneButton,
        pluginsButton,updatesButton,addMods,playButton;
    bool layoutReady,fullScreen;
    Rectangle previousBounds,folderCard,modCard,profileCard,nameField;
    FormWindowState previousState;
    readonly ToolTip windowTips=new ToolTip();

    void UpdateScreenButton() {
        screenButton.Glyph=fullScreen?"collapse":"expand";
        screenButton.Text=Lang.Text(fullScreen?"Exit full screen":"Full screen");
        windowTips.SetToolTip(screenButton,screenButton.Text+(fullScreen?" (Esc / F11)":" (F11)"));
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.F11 || (key==Keys.Escape && fullScreen)) {
            if(!busy) ToggleFullScreen();
            return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    void ToggleFullScreen() {
        if(!fullScreen) {
            var monitor=Screen.FromControl(this);
            previousState=WindowState;
            previousBounds=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
            WindowState=FormWindowState.Normal;
            MinimumSize=Size.Empty;
            FormBorderStyle=FormBorderStyle.None;
            Bounds=monitor.Bounds;
        } else {
            WindowState=FormWindowState.Normal;
            FormBorderStyle=FormBorderStyle.Sizable;
            MinimumSize=SizeFromClientSize(new Size(800,564));
            Bounds=previousBounds;
            WindowState=previousState;
        }
        fullScreen=!fullScreen;
        UpdateScreenButton();
    }
    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        if(layoutReady && WindowState!=FormWindowState.Minimized) ArrangeWindow();
    }
    protected override void Dispose(bool disposing) {
        if(disposing) windowTips.Dispose();
        base.Dispose(disposing);
    }
    void ArrangeWindow() {
        int w=ClientSize.Width,h=ClientSize.Height;
        if(w<800 || h<564) return;
        bool compact=h<668;
        int top=compact?76:94, bottom=h-(compact?80:92);
        int side=Math.Max(300,Math.Min(420,328+(w-1020)/6));
        int right=w-24-side-16;
        int mainTop=top+(compact?78:90);
        bool narrow=right<646;
        folderCard=new Rectangle(24,top,right-24,compact?66:76);
        modCard=new Rectangle(24,mainTop,right-24,bottom-mainTop);
        profileCard=new Rectangle(right+16,top,side,bottom-top);
        SuspendLayout();
        try {
            int header=compact?10:19;
            titleLabel.SetBounds(85,header-8,230,35);
            subtitle.SetBounds(88,header+27,227,20);
            language.SetBounds(w-124,header+1,100,38);
            helpButton.SetBounds(w-290,header,152,40);
            screenButton.SetBounds(w-478,header,176,40);
            int middle=top+folderCard.Height/2;
            folderLabel.SetBounds(43,middle-26,right-178,21);
            folder.SetBounds(70,middle,right-206,22);
            browseButton.SetBounds(right-126,middle-20,106,40);

            int headingWidth=narrow?right-64:right-383;
            modTitle.SetBounds(43,mainTop+10,headingWidth,31);
            versions.SetBounds(44,mainTop+41,headingWidth,22);
            int actions=mainTop+(narrow?64:13);
            int buttonWidth=narrow?(right-72)/2:164;
            updatesButton.SetBounds(narrow?44:right-336,actions,buttonWidth,42);
            addMods.SetBounds(narrow?52+buttonWidth:right-164,actions,narrow?buttonWidth:144,42);
            int listTop=mainTop+(narrow?112:71);
            localMods.SetBounds(44,listTop,right-64,bottom-97-listTop);
            int graphicsLeft=narrow?196:242;
            graphicsLabel.SetBounds(43,bottom-78,graphicsLeft-47,26);
            graphics.SetBounds(graphicsLeft,bottom-85,right-graphicsLeft-22,38);
            graphics.DropDownWidth=Math.Max(graphics.Width,380);
            installNote.SetBounds(44,bottom-42,right-64,40);

            int x=profileCard.Left+22, width=side-44;
            activeLabel.SetBounds(x+17,top+(compact?9:16),width-17,21);
            active.SetBounds(x-3,top+(compact?30:40),width+4,33);
            packs.SetBounds(x,top+(compact?65:78),width,38);
            switchButton.SetBounds(x-1,packs.Bottom+8,width+2,40);
            int nameTop=top+(compact?165:192);
            nameLabel.SetBounds(x-3,nameTop,width+2,22);
            nameField=new Rectangle(x,nameTop+(compact?25:30),width,38);
            newName.SetBounds(x+11,nameField.Y+9,width-22,24);
            int createY=nameField.Bottom+9;
            emptyButton.SetBounds(x-1,createY,(width-6)/2,40);
            cloneButton.SetBounds(emptyButton.Right+8,createY,width+1-emptyButton.Width-7,40);
            packNote.SetBounds(x-2,createY+46,width+4,compact?43:51);
            pluginsButton.SetBounds(x-1,bottom-(compact?78:92),width+2,42);
            trustNote.SetBounds(x-2,pluginsButton.Bottom+(compact?4:10),width+3,24);

            int footerY=bottom+(compact?20:30);
            status.SetBounds(54,footerY-8,w-505,64);
            status.AutoEllipsis=true;
            install.SetBounds(w-245,footerY,222,48);
            playButton.SetBounds(w-434,footerY,177,48);
        } finally { ResumeLayout(true); }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if(!layoutReady) return;
        var g=e.Graphics;
        Theme.Mark(g,25,helpButton.Top-1);
        int width=ClientSize.Width-48;
        Theme.Line(g,24,folderCard.Top-12,width);
        foreach(var card in new[]{folderCard,modCard,profileCard})
            Theme.Box(g,card.X,card.Y,card.Width,card.Height,12,Theme.Card,Theme.Edge);
        Theme.Icon(g,"folder",45,folder.Top+3,Theme.Muted);
        Theme.Line(g,46,localMods.Top-3,modCard.Width-44);
        Theme.Line(g,46,localMods.Bottom+3,modCard.Width-44);
        Theme.Box(g,nameField.X,nameField.Y,nameField.Width,nameField.Height,7,Theme.Field,newName.Focused?Theme.Mint:Theme.Edge);
        using(var b=new SolidBrush(Theme.Mint)) g.FillEllipse(b,nameField.X+2,activeLabel.Top+6,8,8);
        Theme.Line(g,nameField.X,nameLabel.Top-10,nameField.Width);
        Theme.Line(g,nameField.X,pluginsButton.Top-9,nameField.Width);
        Theme.Line(g,24,install.Top-12,width);
        Theme.Icon(g,"guide",26,install.Top+15,Theme.Muted);
    }
}
