using System;
using System.Drawing;
using System.Windows.Forms;

sealed class QuickGuide : Form {
    readonly Color accent=Theme.Mint;
    readonly Panel languages=new Panel(), guide=new Panel();
    readonly Label[] titles=new Label[4], notes=new Label[4];
    readonly Label heading;
    readonly Button back, done;
    readonly bool firstRun;
    public bool Russian {get;private set;}

    static readonly string[][] steps={
        new[]{
            "Check the game folder",
            "Close Nuclear Option. If the detected path is wrong, use Browse to select the folder containing NuclearOption.exe.",
            "Keep your current mods",
            "Enter a new pack name. Choose Clone active to copy your setup or Start empty for a clean pack. The new pack becomes active immediately.",
            "Install your mods",
            "Choose mods and click Install selected to set up BepInEx. Click Add mods in Mod selection to import trusted DLLs or ZIPs and enable them for this pack.",
            "Switch packs and play",
            "With the game closed, choose a saved pack and click Switch modpack. Plugins and settings switch together. Click Play via Steam to launch."
        },
        new[]{
            "Проверьте папку игры",
            "Закройте Nuclear Option. Если путь неверный, нажмите «Обзор» и выберите папку с файлом NuclearOption.exe.",
            "Сохраните свои моды",
            "Введите название новой сборки. Нажмите «Копировать» для создания копии текущей сборки или «Создать пустую», чтобы начать с нуля. Новая сборка сразу станет активной.",
            "Установите моды",
            "Нажмите «Установить выбранное» для установки модов и BepInEx. В разделе «Выбор модов» нажмите «Добавить моды», чтобы импортировать DLL или ZIP и включить их для этой сборки.",
            "Переключайте сборки и запускайте игру",
            "Закройте игру, выберите сборку из списка и нажмите «Переключить сборку». Плагины и настройки меняются вместе. Для запуска нажмите «Играть через Steam»."
        }
    };
    Label Caption(Panel panel,string text,int x,int y,int width,int height,float size,Color color) {
        var label=new Label{Text=text,ForeColor=color,BackColor=panel==guide && y>=84?Theme.Card:Theme.Bg,
            Font=new Font(size>10?"Segoe UI Semibold":"Segoe UI",size)};
        label.SetBounds(x,y,width,height);
        panel.Controls.Add(label);
        return label;
    }
    Button Action(Panel panel,string name,string text,int x,int y,int width,bool primary,EventHandler click) {
        var button=new ModernButton{Name=name,Text=text,BackColor=Theme.Bg,
            Fill=primary?accent:Theme.Button};
        button.FlatAppearance.BorderSize=0;
        button.SetBounds(x,y,width,44);
        button.Click+=click;
        panel.Controls.Add(button);
        return button;
    }
    public QuickGuide(bool first) {
        firstRun=first;
        Text="NO-ModInstaller";
        Font=new Font("Segoe UI",10);
        Theme.Window(this);
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false;
        StartPosition=first?FormStartPosition.CenterScreen:FormStartPosition.CenterParent;
        languages.Dock=guide.Dock=DockStyle.Fill;
        Controls.AddRange(new Control[]{languages,guide});
        languages.Paint+=delegate(object sender,PaintEventArgs e) {
            Theme.Mark(e.Graphics,28,22); Theme.Line(e.Graphics,30,85,500);
        };
        guide.Paint+=delegate(object sender,PaintEventArgs e) {
            Theme.Mark(e.Graphics,27,17);
            for(int i=0;i<4;i++) Theme.Box(e.Graphics,20,75+i*105,600,99,11,Theme.Card,Theme.Edge);
        };
        Caption(languages,"NO-ModInstaller",88,27,410,36,17,ForeColor);
        Caption(languages,"Choose your language",27,102,510,39,19,ForeColor);
        Caption(languages,"Выберите язык",29,143,510,35,15,Theme.Muted);
        Action(languages,"eng","ENG   /   English",29,202,243,false,delegate {ShowGuide(false);});
        Action(languages,"rus","RUS   /   Русский",288,202,243,false,delegate {ShowGuide(true);});
        heading=Caption(guide,"",85,18,530,48,19,ForeColor);
        for(int i=0;i<4;i++) {
            int y=84+i*105;
            Caption(guide,"0"+(i+1),34,y,37,29,12,accent);
            titles[i]=Caption(guide,"",76,y,528,26,12,ForeColor);
            notes[i]=Caption(guide,"",77,y+26,527,60,9.5f,Theme.Muted);
        }
        back=Action(guide,"back","",30,514,190,false,delegate {ShowLanguages();});
        done=Action(guide,"done","",380,514,230,true,delegate {DialogResult=DialogResult.OK;});
        if(first) ShowLanguages(); else ShowGuide(Lang.Russian);
    }
    void ResizePage(int width,int height) {
        Point center=new Point(Left+Width/2,Top+Height/2);
        ClientSize=new Size(width,height);
        if(Visible) {
            var area=Screen.FromPoint(center).WorkingArea;
            Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,center.X-Width/2)),
                               Math.Max(area.Top,Math.Min(area.Bottom-Height,center.Y-Height/2)));
        }
    }
    void ShowLanguages() {
        AcceptButton=null;
        guide.Visible=false;
        ResizePage(560,275);
        languages.Visible=true;
        languages.Controls[Lang.Russian?"rus":"eng"].Select();
    }
    void ShowGuide(bool russian) {
        Russian=russian;
        languages.Visible=false;
        ResizePage(640,585);
        heading.Text=russian?"Краткое руководство":"Quick guide";
        var copy=steps[russian?1:0];
        for(int i=0;i<4;i++) {
            titles[i].Text=copy[2*i];
            notes[i].Text=copy[2*i+1];
        }
        back.Visible=firstRun;
        back.Text=russian?"Сменить язык":"Change language";
        done.Text=firstRun?(russian?"Открыть установщик":"Open launcher"):(russian?"Закрыть":"Close");
        guide.Visible=true;
        AcceptButton=done;
        done.Select();
    }
}
