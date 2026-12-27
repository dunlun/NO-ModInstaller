import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import QtQuick.Dialogs
import QtQuick.Window

ApplicationWindow {
    id: win
    // Replace ApplicationWindow's safe-area binding, including on DPI/state changes.
    // Qt 6.8 has no topPadding property. Only the workspace header needs clearance.
    Binding {
        target: "topPadding" in win ? win : null
        property: "topPadding"
        value: 0
    }
    title: "DNL  —  DunluN's Mod Launcher"
    width: Math.min(1150,Screen.desktopAvailableWidth-30)
    height: Math.min(760,Screen.desktopAvailableHeight-55)
    minimumWidth: 840; minimumHeight: 560
    readonly property color workspaceColor: scheme.id==="default"?"#0b111b"
                         :scheme.id==="rose-pine"?"#14121F"
                         :scheme.light?surfaces.workspace:scheme.colors[1]
    color: workspaceColor
    font.family: "Segoe UI"; font.pixelSize: 14
    readonly property color mint: themed("#62edcf")
    readonly property color muted: themed("#95a6b9")
    readonly property color panel: scheme.light?surfaces.card:themed("#161e29")
    readonly property color sidebarColor: scheme.light?surfaces.sidebar:themed("#101a26")
    readonly property color edge: scheme.light?surfaces.border:themed("#273442")
    readonly property var schemes: [
        {id:"default",name:t("Default","По умолчанию"),colors:["#0b111b","#0f161f","#212e3d","#273442","#ecf2fa","#95a6b9","#62edcf","#09271f","#95dacf","#ffaaa2"]},
        {id:"nord",name:"Nord",colors:["#2E3440","#242933","#3B4252","#4C566A","#ECEFF4","#B8C3D4","#88C0D0","#2E3440","#A3BE8C","#BF616A"]},
        {id:"catppuccin-mocha",name:"Catppuccin Mocha",colors:["#1E1E2E","#181825","#313244","#45475A","#CDD6F4","#A6ADC8","#CBA6F7","#1E1E2E","#A6E3A1","#F38BA8"]},
        {id:"dracula",name:"Dracula",colors:["#282A36","#21222C","#44475A","#6272A4","#F8F8F2","#B8BED8","#BD93F9","#282A36","#50FA7B","#FF5555"]},
        {id:"tokyo-night",name:"Tokyo Night",colors:["#1A1B26","#16161E","#292E42","#414868","#C0CAF5","#9AA5CE","#7AA2F7","#16161E","#9ECE6A","#F7768E"]},
        {id:"gruvbox",name:"Gruvbox",colors:["#282828","#1D2021","#3C3836","#665C54","#EBDBB2","#BDAE93","#FABD2F","#282828","#B8BB26","#FB4934"]},
        {id:"everforest",name:"Everforest",colors:["#2D353B","#232A2E","#3D484D","#56635F","#D3C6AA","#A7B8A7","#A7C080","#232A2E","#83C092","#E67E80"]},
        {id:"rose-pine",name:"Rosé Pine",colors:["#191724","#1F1D2E","#26233A","#524F67","#E0DEF4","#A6A2BC","#EBBCBA","#191724","#9CCFD8","#EB6F92"]},
        {id:"solarized-dark",name:"Solarized Dark",colors:["#002B36","#00212B","#073642","#45646D","#B2C5C6","#93A1A1","#2AA198","#00212B","#859900","#DC322F"]},
        {id:"graphite",name:"Graphite",colors:["#252525","#1B1B1B","#363636","#505050","#EAEAEA","#B1B1B1","#A9C7F5","#172A45","#8FC9A3","#FF8A85"]},
        {id:"github-light",name:"GitHub Light",light:true,colors:["#F6F8FA","#FFFFFF","#EAEFF3","#D0D7DE","#1F2328","#59636E","#0969DA","#FFFFFF","#1A7F37","#CF222E"]},
        {id:"catppuccin-latte",name:"Catppuccin Latte",light:true,colors:["#EFF1F5","#FFFFFF","#E6E9EF","#BCC0CC","#4C4F69","#5C5F77","#8839EF","#FFFFFF","#407B25","#D20F39"]},
        {id:"solarized-light",name:"Solarized Light",light:true,colors:["#FDF6E3","#FFFBEF","#EEE8D5","#C9C4B2","#415B64","#586E75","#176B9C","#FFFFFF","#637500","#DC322F"]},
        {id:"rose-pine-dawn",name:"Rosé Pine Dawn",light:true,colors:["#FAF4ED","#FFFAF3","#F2E9E1","#D9CEC6","#575279","#6E6A86","#906291","#FFFFFF","#286983","#B4637A"]},
        {id:"nord-snow",name:"Nord Snow",light:true,colors:["#ECEFF4","#FFFFFF","#E5E9F0","#B8C5D6","#2E3440","#4C566A","#476989","#FFFFFF","#49753D","#A4414E"]}
    ]
    property string schemeId: backend.colorScheme()
    readonly property var scheme: schemes.find(s=>s.id===schemeId)||schemes[0]
    readonly property bool lightDecoration: !!scheme.light
    onLightDecorationChanged: decoration.setLight(lightDecoration)
    readonly property bool operationBusy: backend.busy
    readonly property bool headerBlocked: operationBusy || settings.visible || guide.visible || prompt.visible
        || detailsPanel.visible || picker.visible || receive.visible || shareBox.visible
    readonly property var lightSurfaces: ({
        "github-light": {workspace:"#EFF2F5",sidebar:"#FFFFFF",selected:"#DDEBFC"},
        "catppuccin-latte": {workspace:"#E6E9EF",sidebar:"#F5F6FA",selected:"#E8DDF9"},
        "solarized-light": {workspace:"#F0EAD9",sidebar:"#FFFCF3",selected:"#E1EBEB"},
        "rose-pine-dawn": {workspace:"#F0E9E2",sidebar:"#FFFAF3",selected:"#EEDFE8"},
        "nord-snow": {workspace:"#E5E9F0",sidebar:"#F8FAFC",selected:"#DCE7F2"}
    })
    function blend(surface,foreground,amount) {
        const c=Qt.lighter(foreground,1)
        return Qt.tint(surface,Qt.rgba(c.r,c.g,c.b,amount))
    }
    readonly property var surfaces: {
        const s=lightSurfaces[scheme.id]||{workspace:scheme.colors[0],sidebar:scheme.colors[1],
                                           selected:blend(scheme.colors[1],scheme.colors[6],0.13)}
        const text=scheme.colors[4],accent=scheme.colors[6]
        return {
            workspace:s.workspace,sidebar:s.sidebar,card:s.sidebar,elevated:s.sidebar,
            banner:blend(s.sidebar,accent,0.07),input:s.sidebar,
            button:blend(s.sidebar,text,0.07),hover:blend(s.sidebar,text,0.06),
            cardHover:blend(s.sidebar,text,0.04),selected:s.selected,
            pressed:blend(s.sidebar,accent,0.22),focus:accent,
            border:blend(s.sidebar,text,0.14),separator:blend(s.sidebar,text,0.10),
            text:text,textSecondary:scheme.colors[5],textDisabled:blend(s.sidebar,text,0.50),
            accent:accent,selectedText:blend(accent,text,0.50),onAccent:scheme.colors[7],success:scheme.colors[8],
            warning:blend(text,"#C77C00",0.30),error:scheme.colors[9]
        }
    }
    function themed(original) {
        if(scheme.id==="default") return original
        if(scheme.light && original==="#f9c780") return surfaces.warning
        const groups=[
            ["#0b111b","#161e29","#101a26","#183831","#172434"],
            ["#0f161f"],
            ["#212e3d","#2c3b4b","#202c39","#202e3a","#193530","#2b3b4b","#394859"],
            ["#273442","#42505e","#387a6a"],
            ["#ecf2fa","#e0e9f4","#f2f6fa","#c1cfdf","#b9d9d4","#c3d1db","#eaf2fa","#94bad0"],
            ["#95a6b9","#84b4c3"],
            ["#62edcf","#488879","#91f7d8","#326658","#95dacf","#92c4ff"],
            ["#09271f","#11382e","#e4fff7"],
            ["#f9c780"],
            ["#ff9997","#ff9b90","#ffaaa2","#ffac98"]
        ]
        const index=groups.findIndex(group=>group.includes(original))
        return index<0?original:scheme.colors[index]
    }
    readonly property bool compact: width<1020
    property bool ru: backend.russian()
    property string page: "home"
    onPageChanged:pageIn.restart()
    onViewModeChanged:if(layoutIn) layoutIn.restart()
    property var db: backend.data
    property string note: ""
    property bool failed: false
    property string query: ""
    property int libraryOrder:0
    property int browserOrder:0
    property int browserFilter:0
    function sortedMods(items,order) {
        return items.sort((a,b)=>{
            if(order===2 && a.on!==b.on) return a.on?-1:1
            if(order===3) {
                const x=(a.version||"").split("."),y=(b.version||"").split(".")
                for(let i=0;i<Math.max(x.length,y.length);i++){
                    const d=(parseInt(y[i])||0)-(parseInt(x[i])||0)
                    if(d) return d
                }
            }
            if(order===4 && a.author!==b.author) return a.author.localeCompare(b.author)
            return (order===1?-1:1)*a.name.localeCompare(b.name)
        })
    }
    function browse(items,term,filter,order) {
        const q=term.trim().toLowerCase()
        return sortedMods(items.filter(m=>{
            if(filter===1 && m.status!=="install") return false
            if(filter===2 && !["ok","update","local"].includes(m.status)) return false
            if(filter===3 && m.status!=="update") return false
            return [m.name,m.author,m.description,m.ru,m.source,m.requires.join(" ")].join(" ").toLowerCase().includes(q)
        }),order)
    }
    function inspectMod(m) {
        detailsPanel.mod=m
        detailsPanel.open()
    }
    function localDrop(urls) {
        if(!urls || urls.length!==1) return ""
        const path=backend.local(urls[0])
        return /^[a-z]:[\\/].+\.(dll|zip)$/i.test(path)?path:""
    }
    property int viewMode: backend.viewMode()
    property string packName: ""
    property string exporting: ""
    property string upgradeTag: ""
    property bool previewTransfer: false
    property var transfer: ({phase:"",file:"",received:0,total:-1,index:1,count:1})
    function sizeText(bytes) {
        const unit=bytes>=1048576?2:bytes>=1024?1:0
        return (bytes/Math.pow(1024,unit)).toLocaleString(Qt.locale(ru?"ru_RU":"en_US"),"f",unit?1:0)
            +" "+(ru?["Б","КиБ","МиБ"]:["B","KiB","MiB"])[unit]
    }
    property bool maximizedBefore: false
    function t(en,rs) {return ru?rs:en}
    function message(msg) {
        if(!ru) return msg
        if(msg.startsWith("Version unavailable: ")) return "Версия недоступна: "+msg.slice(21)
        return ({
            "Invalid or incomplete DNL code.":"Неверный или неполный код DNL.",
            "Resolve duplicate plugins before sharing.":"Устраните дубликаты модов перед отправкой.",
            "Close Nuclear Option first.":"Сначала закройте Nuclear Option.",
            "Installed files changed. Rollback cancelled.":"Установленные файлы изменились. Откат отменён.",
            "Backup checksum mismatch.":"Контрольная сумма резервной копии не совпадает. Откат отменён.",
            "No rollback available.":"Нет доступной версии для отката.",
            "Refresh the version list.":"Обновите список версий.",
            "Cannot replace local files.":"Нельзя заменить локальные файлы.",
            "Install BepInEx first.":"Сначала установите BepInEx.",
            "Select the folder containing NuclearOption.exe and NuclearOption_Data.":"Выберите папку с NuclearOption.exe и NuclearOption_Data.",
            "A modpack with that name already exists.":"Сборка с таким названием уже существует.",
            "Use 1–48 letters, numbers, spaces, underscores or hyphens.":"Используйте 1–48 букв, цифр, пробелов, дефисов или подчёркиваний.",
            "Some GitHub checks failed. Using saved versions.":"Не все релизы GitHub доступны. Используются сохранённые версии.",
            "Using the embedded catalog.":"Используется встроенный каталог.",
            "Already imported. Use a distinct filename.":"Уже импортировано. Выберите другое имя файла.",
            "Invalid modpack.":"Неверный формат сборки.",
            "Enter owner/repository.":"Укажите владельца и репозиторий: owner/repository.",
            "No verified DLL or ZIP assets.":"В релизе нет файлов DLL или ZIP с контрольной суммой."
        })[msg]||msg
    }
    function label(name) {
        if(name==="My original setup") return "default"
        if(name && name.toLowerCase()==="default" && (db.packs||[]).some(p=>p.name==="My original setup")) return name+" (2)"
        return name||"—"
    }
    function linked(m) {
        return m.packs.length?m.packs.map(p=>label(p)).join("  ·  "):t("Unassigned","Без сборки")
    }
    function deleteMod(m) {
        const pack=m.packs.includes(db.active)?db.active:(m.packs[0]||"")
        const where=pack?t(" from “"," из сборки «")+label(pack)+t("”","»"):t(" from your library"," из библиотеки")
        ask(t("Delete mod?","Удалить мод?"),t("Permanently delete ","Удалить навсегда ")+m.name+where+"?","removeMod",m.name,pack)
    }
    property string activeOperation:""
    readonly property bool toggling:activeOperation==="toggle"
    readonly property bool diagnosticScanning:activeOperation==="diagnostics"
    readonly property bool silentOperation:diagnosticScanning || activeOperation==="sort"
    function send(op,arg="",value="") {
        if(backend.busy) return
        activeOperation=op
        if(!toggling || failed) note=""
        failed=false
        backend.run(op,String(arg),String(value))
    }
    function go(p) {page=p;query="";search.clear();note="";failed=false}
    function suggestedPack(name) {
        const used=(db.packs||[]).map(p=>label(p.name).toLowerCase())
        let candidate=name
        for(let i=2;used.includes(candidate.toLowerCase());i++) {
            const suffix=" "+i
            candidate=name.slice(0,48-suffix.length).trim()+suffix
        }
        return candidate
    }
    function full() {
        if(visibility===Window.FullScreen) {
            if(maximizedBefore) showMaximized(); else showNormal()
        } else {maximizedBefore=visibility===Window.Maximized;showFullScreen()}
    }
    function ask(title,body,op,arg="",value="",edit=false) {
        prompt.heading=title;prompt.body=body;prompt.op=op;prompt.arg=arg
        prompt.edit=edit;entry.text=value;prompt.open()
        if(edit){entry.forceActiveFocus();entry.selectAll()}
    }
    function toggle(m) {
        if(!m.on) {
            const r=db.catalog.find(c=>c.name===m.name)
            if(r && r.requires.length && !db.mods.some(v=>v.name===r.requires[0] && v.on)) {
                ask(t("Enable dependencies","Включить зависимости"),m.name+"  +  "+r.requires.join(", "),"toggle",m.name)
                return
            }
        }
        send("toggle",m.name)
    }
    function install(items, key, version="") {
        let names=[]
        for(let m of items) {
            names.push(m.name+"  "+m.version)
            for(let dep of m.requires) {
                let d=db.catalog.find(v=>v.name===dep)
                if(d && d.status!=="ok") names.push(d.name+"  "+d.version)
            }
            if(m.name==="Aryx Weapons Pack" && !m.enabled && db.catalog.some(v=>v.name==="NO-GPD" && v.status==="ok")) names.push("NO-GPD  /  Aryx")
        }
        ask(t("Install in ","Установить в ")+label(db.active),names.filter((v,i,a)=>a.indexOf(v)===i).join("\n")+
            (version?t("\n\nOlder builds may be incompatible with your game or other mods.","\n\nСтарые версии могут быть несовместимы с игрой или другими модами."):"")+
            t("\n\nReplaced files will be backed up. Only install trusted plugins.","\n\nБудут созданы резервные копии. Устанавливайте только проверенные моды."),version?"version":"install",key,version)
    }
    function setup(mode) {
        ask("Frame Generation  /  "+mode,t("Run the author's Setup.cmd in your game folder? This changes graphics files separately. DLSS downloads NVIDIA files.","Запустить Setup.cmd автора для папки игры? Графические файлы меняются отдельно. DLSS загружает файлы NVIDIA."),"graphics",mode)
    }
    onClosing: close=>{close.accepted=!backend.busy}
    Shortcut {sequence:"F11";enabled:!silentOperation;onActivated:full()}
    Shortcut {sequence:"Escape";enabled:!silentOperation && visibility===Window.FullScreen && !settings.visible;onActivated:full()}
    Component.onCompleted: {
        decoration.setLight(lightDecoration)
        if(!testing) {
            backend.checkInBackground()
            if(backend.path) send("scan")
            if(backend.first()) guide.open()
        } else packName="dunlun"
    }
    Connections {
        target: backend
        function onProgress(phase,file,received,total,index,count) {
            win.transfer={phase:phase,file:file,received:received,total:total,index:index,count:count}
        }
        function onAvailable(tag) {upgradeTag=tag}
        function onFinished(op,error) {
            activeOperation=""
            if(op==="scan" && settings.scanning) {
                settings.scanning=false
                settings.problem=error
                if(error) return
            }
            if(op==="code" && error) {receive.problem=error;receive.open();return}
            if(error) {failed=true;note=error;return}
            if(op==="share") {shareBox.exact=!!db.sharing.exact;shareBox.open();return}
            if(op==="toggle" || op==="sort") return
            if(op==="versions") {picker.open();return}
            if(op==="version" || op==="rollback") {
                note=op==="rollback"?t("Previous version restored.","Предыдущая версия восстановлена."):t("Selected version installed.","Выбранная версия установлена.")
                return
            }
            if(op==="diagnostics") {
                if(page!=="diagnostics") diagnosticTab=0
                go("diagnostics")
                return
            }
            if(op==="catalog" || op==="updates" || op==="preview" || op==="code") {
                go(op==="code"?"preview":op);note=db.warning||"";failed=!!note
                if(page==="preview") packName=suggestedPack(db.preview)
            } else if(op==="github") go("assets")
            else if(op==="pack" || op==="new" || op==="clone" || op==="restore") go("packs")
            else if(op==="switch" || op==="asset" || op==="local" || op==="scan") go("home")
            else if(op==="check") {
                upgradeTag=(db.update||{}).tag||""
                if(upgradeTag) ask(t("Update launcher","Обновить лаунчер"),"DNL  0.9.4 Beta   →   "+upgradeTag,"upgrade")
                else note=t("DNL is up to date.","Установлена последняя версия DNL.")
            } else if(op==="removeMod") {
                note=t("Mod deleted.","Мод удалён.")
            } else if(op==="graphics") note=t("Select DirectX 12 for DLSS or Vulkan for FSR in Steam.","Выберите DirectX 12 для DLSS или Vulkan для FSR в Steam.")
            else note=t("Done","Готово")
        }
    }
    component Txt: Text {
        font.family:"Segoe UI";font.pixelSize:14;color:themed("#ecf2fa");elide:Text.ElideRight
        textFormat:Text.PlainText;verticalAlignment:Text.AlignVCenter
    }
    // Animate only the highlight. Selection and its contrasting text switch together.
    component ButtonSurface: Rectangle {
        required property Button control
        property bool accentFill:false
        Rectangle {
            anchors.fill:parent
            anchors.margins:parent.border.width
            radius:parent.radius
            color:scheme.light?"black":"white"
            readonly property real strength:accentFill?(scheme.light?0.14:0.22):(scheme.light?0.09:0.12)
            opacity:!control.enabled?0:control.down?strength+0.10:control.hovered?strength:0
            Behavior on opacity {enabled:!testing;NumberAnimation {duration:100}}
        }
    }
    component Btn: Button {
        id:b
        hoverEnabled:true
        property bool primary:false
        property bool flatStyle:false
        property bool danger:false
        property color idleColor:flatStyle?"transparent":scheme.light?surfaces.button:themed("#212e3d")
        implicitHeight:36;implicitWidth:Math.max(34,contentItem.implicitWidth+24)
        opacity:enabled?1:0.43
        scale:down?0.965:1
        Behavior on scale {NumberAnimation {duration:95;easing.type:Easing.OutCubic}}
        contentItem: Txt {
            text:b.text;horizontalAlignment:Text.AlignHCenter;font.weight:Font.DemiBold
            color:b.primary?themed("#09271f"):b.danger?themed("#ff9997"):b.flatStyle?mint:themed("#e0e9f4")
        }
        background:ButtonSurface {
            control:b;accentFill:b.primary
            radius:8;border.width:b.visualFocus?2:0
            border.color:b.primary?themed("#09271f"):scheme.light?surfaces.focus:mint
            color:b.primary?mint:b.idleColor
        }
    }
    component Field: TextField {
        implicitHeight:37;color:themed("#f2f6fa");leftPadding:12;rightPadding:10
        placeholderTextColor:muted;selectionColor:themed("#326658")
        background:Rectangle {color:scheme.light?surfaces.input:themed("#0f161f");border.color:parent.activeFocus?mint:edge;radius:8}
    }
    component Card: Rectangle {color:panel;radius:12;border.color:edge;clip:true}
    component Caption: Txt {color:muted;font.pixelSize:11;font.letterSpacing:1.3;font.weight:Font.DemiBold}
    component PaletteSwatches: Row {
        property var colors:[]
        spacing:2
        Repeater {
            model:parent.colors
            Rectangle {
                required property var modelData
                width:14;height:18;radius:3;color:modelData;border.color:edge
            }
        }
    }
    component Nav: Btn {
        id:n
        property string symbol
        property bool selected:false
        property bool scanning:false
        Layout.fillWidth:true;implicitHeight:win.height<630?33:win.height<700?39:44
        contentItem: RowLayout {
            spacing:compact?7:12
            Txt {text:n.symbol;color:n.selected?(scheme.light?surfaces.selectedText:mint):muted;font.family:"Segoe MDL2 Assets";font.pixelSize:17;Layout.leftMargin:9}
            Txt {text:n.text;color:n.selected?(scheme.light?surfaces.selectedText:mint):themed("#c1cfdf");font.weight:Font.DemiBold;Layout.fillWidth:true}
            BusyIndicator {visible:n.scanning;running:visible;Layout.preferredWidth:20;Layout.preferredHeight:20}
        }
        background:ButtonSurface {
            control:n
            radius:9;color:n.selected?(scheme.light?surfaces.selected:themed("#193530")):win.sidebarColor
            border.width:scheme.light && n.activeFocus?2:0
            border.color:scheme.light?surfaces.focus:"transparent"
            Behavior on color {ColorAnimation {duration:160}}
        }
    }
    RowLayout {
        anchors.fill:parent;spacing:0;enabled:!backend.busy || toggling || silentOperation
        Rectangle {
            Layout.preferredWidth:compact?190:222;Layout.fillHeight:true;color:win.sidebarColor
            ColumnLayout {
                anchors.fill:parent;anchors.margins:14;spacing:5
                ColumnLayout {
                    objectName:"window-brand"
                    Layout.topMargin:6;Layout.bottomMargin:win.height<630?6:20;Layout.leftMargin:7;spacing:4
                    RowLayout {
                        spacing:10
                        Image {
                            id:brandingIcon
                            objectName:"branding-icon"
                            source:scheme.id==="default"
                                ? backend.iconImage(win.workspaceColor.toString(),scheme.colors[6],"#F3FCFF",false)
                                : backend.iconImage(scheme.colors[1],scheme.colors[6],scheme.colors[4],!!scheme.light)
                            sourceSize.width:288;sourceSize.height:288;mipmap:true
                            Layout.preferredWidth:compact || win.height<630?58:72;Layout.preferredHeight:Layout.preferredWidth
                        }
                        Txt {text:"DNL";font.pixelSize:35;font.weight:Font.Black;font.italic:true;font.letterSpacing:2}
                    }
                    Txt {text:"DunluN's Mod Launcher";color:mint;font.pixelSize:compact?12:13;font.weight:Font.DemiBold}
                }
                Caption {text:t("WORKSPACE","БИБЛИОТЕКА");Layout.leftMargin:12;Layout.bottomMargin:6}
                Nav {text:t("My mods","Мои моды");symbol:"\ue8a9";selected:page==="home";onClicked:go("home")}
                Nav {text:t("Browse mods","Каталог модов");symbol:"\ue721";selected:page==="catalog";enabled:!!db.ready;onClicked:send("catalog")}
                Nav {text:t("Add mods","Добавить моды");symbol:"\ue710";selected:["add","assets"].includes(page);enabled:!!db.ready;onClicked:go("add")}
                Nav {text:t("Modpacks","Сборки");symbol:"\ue8b7";selected:["packs","preview","trash"].includes(page);enabled:!!db.valid;onClicked:go("packs")}
                Nav {text:t("Mod updates",compact?"Обновить моды":"Обновления модов");symbol:"\ue895";selected:page==="updates";enabled:!!db.ready;onClicked:send("updates")}
                Nav {text:t("Diagnostics","Диагностика");symbol:"\ue9d9";selected:page==="diagnostics";scanning:diagnosticScanning && page!=="diagnostics";enabled:!!db.valid;onClicked:send("diagnostics")}
                Item {Layout.fillHeight:true}
                Nav {text:t("Quick guide","Инструкция");symbol:"\ue897";onClicked:guide.open()}
                Nav {text:t("Settings","Настройки");symbol:"\ue713";onClicked:settings.open()}
                Rectangle {Layout.topMargin:9;Layout.bottomMargin:4;Layout.fillWidth:true;implicitHeight:1;color:scheme.light?surfaces.separator:edge}
                Caption {text:"DNL   /   v0.9.4 Beta";Layout.alignment:Qt.AlignHCenter;Layout.bottomMargin:3}
                Btn {text:upgradeTag?t("Update to ","Обновить до ")+upgradeTag:t("Update launcher","Обновить лаунчер")
                    primary:!!upgradeTag;Layout.fillWidth:true;onClicked:send("check")
                    ToolTip.visible:hovered;ToolTip.text:t("Check for DNL updates","Проверить обновления DNL")}
            }
        }
        ColumnLayout {
            id:workspace
            Layout.fillWidth:true;Layout.fillHeight:true;Layout.margins:compact?16:26;spacing:14
            Layout.topMargin:decoration.topInset>0?decoration.topInset+12:Layout.margins
            transform:Translate {id:slide}
            ParallelAnimation {
                id:pageIn
                NumberAnimation {target:workspace;property:"opacity";from:0.45;to:1;duration:175}
                NumberAnimation {target:slide;property:"x";from:14;to:0;duration:210;easing.type:Easing.OutCubic}
            }
            RowLayout {
                objectName:"window-header"
                Btn {visible:["preview","trash","assets"].includes(page);text:"←";onClicked:go(page==="preview"||page==="trash"?"packs":"add")}
                Txt {
                    objectName:"window-heading"
                    Layout.fillWidth:true;font.pixelSize:compact?23:27;font.bold:true
                    text:({home:t("My mods","Мои моды"),packs:t("Manage modpacks","Управление сборками"),trash:t("Deleted packs","Удалённые сборки"),
                        preview:t("Pack preview","Просмотр сборки")+"  /  "+db.preview,add:t("Add mods","Добавить моды"),assets:db.repo,
                         catalog:t("Browse mods","Каталог модов"),updates:t("Updates","Обновления"),diagnostics:t("Diagnostics","Диагностика")})[page]||""
                }
                Btn {
                    id:scanAgain
                    visible:page==="diagnostics";primary:true;text:t("Scan again","Проверить снова");onClicked:send("diagnostics")
                    contentItem:RowLayout {
                        spacing:6
                        BusyIndicator {visible:diagnosticScanning;running:visible;Layout.preferredWidth:20;Layout.preferredHeight:20}
                        Txt {text:scanAgain.text;horizontalAlignment:Text.AlignHCenter;font.weight:Font.DemiBold;color:themed("#09271f")}
                    }
                }
                Btn {visible:page==="catalog";text:t("Submit a mod  ↗","Предложить мод  ↗");flatStyle:true
                    onClicked:Qt.openUrlExternally("https://github.com/dunlun/NO-ModInstaller/issues/new?template=mod-submission.yml")}
                Btn {visible:page==="catalog";text:t("Refresh","Обновить");onClicked:send("catalog")}
                Btn {visible:page==="home" && !!db.ready;primary:true;text:t("+  Add mods","+  Добавить моды");onClicked:go("add")}
                Btn {visible:page==="packs";text:t("Import pack","Импорт");onClicked:{receive.problem="";receive.current=false;codeField.clear();receive.open()}}
                Btn {visible:page==="packs";text:t("dunlun pack","Сборка dunlun");primary:true;onClicked:send("preview")}
                Btn {visible:page==="updates";text:t("Update all","Обновить всё");primary:true
                    property var changes:(db.catalog||[]).filter(m=>m.status==="update")
                    enabled:changes.length>0;onClicked:install(changes,"all")}
            }
            Card {
                id:activeBanner
                visible:page==="home";Layout.fillWidth:true;Layout.preferredHeight:win.height<665?112:139
                gradient:Gradient {
                    orientation:Gradient.Horizontal
                    GradientStop {position:0;color:scheme.id==="default"?"#183831":scheme.light?surfaces.banner:Qt.tint(panel,Qt.rgba(mint.r,mint.g,mint.b,0.16))}
                    GradientStop {position:1;color:scheme.id==="default"?"#172434":panel}
                }
                Flight {
                    anchors.fill:parent
                    paletteColors:scheme.colors
                }
                Rectangle {
                    id:bannerShade
                    anchors.left:parent.left;height:parent.height
                    width:Math.min(parent.width*0.78,Math.max(360,activeName.implicitWidth+112))
                    radius:activeBanner.radius
                    gradient:Gradient {
                        orientation:Gradient.Horizontal
                        GradientStop {position:0;color:scheme.id==="default"?"#ad12332f":Qt.rgba(panel.r,panel.g,panel.b,0.68)}
                        GradientStop {position:0.72;color:scheme.id==="default"?"#99143130":Qt.rgba(panel.r,panel.g,panel.b,0.60)}
                        GradientStop {position:1;color:scheme.id==="default"?"#00143130":Qt.rgba(panel.r,panel.g,panel.b,0)}
                    }
                }
                ColumnLayout {
                    anchors.fill:parent;anchors.margins:18;spacing:4
                    Caption {text:"NUCLEAR OPTION   /   "+t("ACTIVE MODPACK","АКТИВНАЯ СБОРКА");color:mint}
                    Txt {id:activeName;text:label(db.active);font.pixelSize:23;font.bold:true;Layout.maximumWidth:parent.width*0.51-18}
                    Txt {text:db.ready?t("●   BepInEx 5 installed","●   BepInEx 5 установлен"):t("BepInEx required","Требуется BepInEx");color:themed("#b9d9d4")}
                }
            }
            RowLayout {
                visible:page==="home";spacing:10
                Caption {text:t("LOCAL PLUGINS","ЛОКАЛЬНЫЕ МОДЫ")+"   /   "+(db.mods||[]).length;Layout.fillWidth:true}
                Btn {visible:(db.mods||[]).length>0;text:["A → Z","Z → A",t("Enabled first","Активные"),t("Version ↓","Версия ↓")][libraryOrder]
                    onClicked:{libraryOrder=(libraryOrder+1)%4;grid.positionViewAtBeginning()}}
                Rectangle {
                    visible:(db.mods||[]).length>0;color:panel;border.color:edge;radius:9
                    implicitWidth:viewButtons.implicitWidth+8;implicitHeight:37
                    Row {
                        id:viewButtons;anchors.centerIn:parent;spacing:2
                        Repeater {
                            model:[t("Tiles","Плитка"),t("List","Список")]
                            delegate:Btn {
                                required property int index
                                required property string modelData
                                width:compact?38:80;height:29
                                primary:viewMode===index;idleColor:panel
                                Accessible.name:modelData
                                contentItem:RowLayout {
                                    spacing:5
                                    Txt {text:["\ue80a","\ue8fd"][index];font.family:"Segoe MDL2 Assets";font.pixelSize:14;color:viewMode===index?themed("#09271f"):muted;horizontalAlignment:Text.AlignHCenter;Layout.fillWidth:compact}
                                    Txt {text:modelData;visible:!compact;font.pixelSize:12;font.weight:Font.DemiBold;color:viewMode===index?themed("#09271f"):muted;Layout.fillWidth:true}
                                }
                                onClicked:{viewMode=index;backend.saveView(index);grid.positionViewAtBeginning()}
                            }
                        }
                    }
                }
                Field {id:search;visible:(db.mods||[]).length>0;placeholderText:t("Search mods","Поиск модов");Layout.preferredWidth:compact?165:200;onTextChanged:query=text.toLowerCase()}
            }
            Item {
                visible:page==="home";Layout.fillHeight:true;Layout.fillWidth:true
                NumberAnimation {id:layoutIn;target:grid;property:"opacity";from:0.55;to:1;duration:180}
                ListView {
                    id:grid;anchors.fill:parent;clip:true;boundsBehavior:Flickable.StopAtBounds
                    readonly property int columns:viewMode===0?Math.max(1,Math.floor(width/345)):1
                    readonly property var matches:sortedMods((db.mods||[]).filter(m=>m.name.toLowerCase().includes(query)),libraryOrder)
                    // Count-based models retain their delegates when a switch changes.
                    model:Math.ceil(matches.length/columns)
                    spacing:8
                    ScrollBar.vertical:ScrollBar {}
                    delegate:RowLayout {
                      id:line
                      required property int index
                      readonly property int first:index*grid.columns
                      spacing:8
                      Repeater {
                       model:Math.max(0,Math.min(grid.columns,grid.matches.length-line.first))
                       delegate:Card {
                        required property int index
                        readonly property var modelData:grid.matches[line.first+index] || {name:"",version:"",packs:[],on:false}
                        objectName:"plugin:"+modelData.name
                        Layout.preferredWidth:Math.floor((grid.width-8)/grid.columns)-8
                        Layout.fillHeight:true
                        implicitHeight:Math.max(viewMode===0?64:58,info.implicitHeight+18)
                        color:tap.containsMouse?(scheme.light?surfaces.cardHover:themed("#202e3a")):panel
                        Behavior on color {ColorAnimation {duration:125}}
                        MouseArea {id:tap;anchors.fill:parent;anchors.rightMargin:48;hoverEnabled:true;cursorShape:Qt.PointingHandCursor;enabled:!!db.ready
                            onClicked:toggle(modelData);ToolTip.visible:containsMouse;ToolTip.delay:650;ToolTip.text:modelData.name+"  "+modelData.version+"\n"+linked(modelData)}
                        RowLayout {
                            anchors.fill:parent;anchors.leftMargin:13;anchors.rightMargin:9;spacing:10
                            Rectangle {implicitWidth:4;implicitHeight:28;radius:3;color:modelData.on?mint:themed("#42505e")
                                Behavior on color {ColorAnimation {duration:190}}}
                            ColumnLayout {
                                id:info;Layout.fillWidth:true;Layout.minimumWidth:0;spacing:2
                                RowLayout {
                                    Layout.fillWidth:true;spacing:7
                                    Txt {text:modelData.name;elide:Text.ElideNone;wrapMode:Text.Wrap;Layout.minimumWidth:0;Layout.maximumWidth:Math.ceil(implicitWidth)+2;Layout.preferredWidth:Layout.maximumWidth;Layout.fillWidth:true;font.weight:Font.DemiBold;font.pixelSize:15}
                                    Txt {text:modelData.version;visible:!!text;color:themed("#95dacf");font.pixelSize:12;Layout.minimumWidth:Math.min(96,implicitWidth);Layout.maximumWidth:96}
                                    Item {Layout.fillWidth:true;Layout.preferredWidth:0}
                                }
                                Txt {text:linked(modelData);Layout.fillWidth:true;Layout.minimumWidth:0;color:muted;font.pixelSize:12}
                            }
                            Btn {
                                implicitWidth:24;implicitHeight:30;flatStyle:true
                                Accessible.name:t("Details","Подробнее")+" "+modelData.name
                                ToolTip.visible:hovered;ToolTip.text:t("Details","Подробнее")
                                contentItem:Txt {text:"\ue946";font.family:"Segoe MDL2 Assets";color:parent.hovered?mint:muted;horizontalAlignment:Text.AlignHCenter}
                                onClicked:inspectMod((db.catalog||[]).find(m=>m.name===modelData.name)||modelData)
                            }
                            Rectangle {
                                implicitWidth:38;implicitHeight:22;radius:11;color:modelData.on?mint:themed("#394859")
                                Behavior on color {ColorAnimation {duration:180}}
                                Rectangle {
                                    x:modelData.on?18:4;y:4;width:14;height:14;radius:7;color:modelData.on?themed("#11382e"):themed("#c3d1db")
                                    Behavior on x {NumberAnimation {duration:210;easing.type:Easing.OutCubic}}
                                    Behavior on color {ColorAnimation {duration:160}}
                                }
                            }
                            Btn {
                                id:bin;implicitWidth:32;implicitHeight:32;flatStyle:true
                                Accessible.name:t("Delete mod","Удалить мод")+" "+modelData.name
                                ToolTip.visible:hovered;ToolTip.text:t("Delete mod","Удалить мод")
                                contentItem:Txt {text:"\ue74d";font.family:"Segoe MDL2 Assets";color:bin.hovered?themed("#ff9997"):muted;horizontalAlignment:Text.AlignHCenter}
                                onClicked:deleteMod(modelData)
                            }
                        }
                       }
                      }
                    }
                }
                Txt {anchors.centerIn:parent;visible:grid.count===0;color:muted;width:parent.width;horizontalAlignment:Text.AlignHCenter;wrapMode:Text.Wrap
                    text:!db.valid?t("Choose the folder containing NuclearOption.exe in Settings","Выберите папку с NuclearOption.exe в настройках"):!db.ready?t("Install BepInEx first. No mods are included.","Установите BepInEx. Моды загружаются отдельно."):query?t("No matches","Ничего не найдено"):t("Use Add mods or preview a pack in Modpacks.","Добавьте моды или выберите готовую сборку.")}
            }
            ColumnLayout {
                visible:page==="add";spacing:12;Layout.fillWidth:true
                Repeater {
                    model:[{title:t("Browse catalog","Каталог модов"),desc:t("Choose individual plugins and review dependencies.","Выберите моды и проверьте зависимости."),action:"catalog"},
                        {title:t("GitHub release","Релиз GitHub"),desc:t("Import a DLL or ZIP from a public repository.","Импорт DLL или ZIP из публичного репозитория."),action:"github"},
                        {title:t("Local file","Локальный файл"),desc:t("Import a DLL or ZIP from your PC, then enable it in My mods.","Импортируйте DLL или ZIP и включите в разделе «Мои моды»."),action:"local"}]
                    delegate:Card {
                        required property var modelData
                        Layout.fillWidth:true;Layout.preferredHeight:84
                        RowLayout {
                            anchors.fill:parent;anchors.margins:16
                            ColumnLayout {
                                Layout.fillWidth:true
                                Txt {text:modelData.title;font.bold:true;font.pixelSize:17}
                                Txt {text:modelData.desc;Layout.fillWidth:true;color:muted}
                            }
                            Btn {text:"→";primary:true;onClicked:{
                                if(modelData.action==="local") localFile.open()
                                else if(modelData.action==="github") ask("GitHub","https://github.com/owner/repository","github","","",true)
                                else send("catalog")
                            }}
                        }
                    }
                }
                Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;text:t("Drop a DLL or ZIP anywhere in DNL. Only import plugins you trust.","Перетащите DLL или ZIP в окно DNL. Используйте проверенные файлы.");color:muted}
            }
            Item {visible:page==="add";Layout.fillHeight:true}
            RowLayout {
                visible:page==="packs"
                Btn {text:t("+  New pack","+  Создать");onClicked:ask(text,t("Create an empty inactive pack.","Создать пустую неактивную сборку."),"new","","",true)}
                Btn {text:t("Deleted","Удалённые");onClicked:go("trash")}
                Item {Layout.fillWidth:true}
                Btn {text:[t("Manual","Вручную"),"A → Z","Z → A"][db.sort||0];onClicked:send("sort",((db.sort||0)+1)%3)}
            }
            Txt {visible:page==="preview";Layout.fillWidth:true;color:muted;wrapMode:Text.Wrap
                text:db.pinned?t("Matching shared versions. A new inactive pack will be created.","Версии из кода. Будет создана новая неактивная сборка."):
                    t("Current catalog versions. Downloads to a new inactive pack. Frame Generation requires separate setup.","Версии из каталога. Будет создана неактивная сборка. Frame Generation устанавливается отдельно.")}
            RowLayout {
                visible:page==="catalog";spacing:7
                Field {id:findMod;Layout.fillWidth:true;Layout.minimumWidth:90;placeholderText:compact?t("Search mods","Поиск модов"):t("Search mods, authors, dependencies","Поиск по модам, авторам, зависимостям")}
                Repeater {
                    model:[t("All","Все"),t("Available","Доступны"),t("Installed","Установлены"),t("Updates","Обновления")]
                    delegate:Btn {
                        required property int index
                        required property string modelData
                        text:modelData;primary:browserFilter===index
                        leftPadding:compact?6:10;rightPadding:leftPadding
                        implicitWidth:Math.ceil(contentItem.implicitWidth)+leftPadding+rightPadding+2
                        onClicked:browserFilter=index
                    }
                }
            }
            RowLayout {
                visible:page==="catalog"
                Caption {Layout.fillWidth:true;text:list.count+" / "+(db.catalog||[]).length+"     ·     "+label(db.active)}
                Btn {flatStyle:true;implicitHeight:27
                    text:t("Sort: ","Порядок: ")+({0:"A → Z",1:"Z → A",3:t("Version ↓","Версия ↓"),4:t("Author","Автор")})[browserOrder]
                    onClicked:browserOrder=({0:1,1:3,3:4,4:0})[browserOrder]}
            }
            ColumnLayout {
                visible:page==="diagnostics";Layout.fillWidth:true;Layout.fillHeight:true;spacing:12
                RowLayout {
                    spacing:10
                    Repeater {
                        model:[t("Active pack","Активная сборка"),t("Log errors","Ошибки журнала"),t("Log warnings","Предупреждения")]
                        delegate:Btn {
                            id:tab
                            required property int index
                            required property string modelData
                            property int total:[findings.length,logData.errors||0,logData.warnings||0][index]
                            property bool selected:diagnosticTab===index
                            Layout.fillWidth:true;Layout.preferredWidth:1;implicitHeight:60
                            Accessible.name:modelData+" "+total
                            onClicked:diagnosticTab=index
                            background:ButtonSurface {
                                control:tab
                                radius:10;color:tab.selected?(scheme.light?surfaces.selected:themed("#193530")):panel
                                border.color:tab.selected?mint:edge
                                Behavior on color {ColorAnimation {duration:120}}
                            }
                            contentItem:RowLayout {
                                spacing:7
                                Txt {text:tab.modelData;Layout.fillWidth:true;font.weight:Font.DemiBold;font.pixelSize:compact?13:15}
                                Txt {text:tab.index && logData.status!=="ok"?"—":tab.total
                                    color:tab.total?(tab.index===2?themed("#f9c780"):themed("#ff9b90")):mint;font.bold:true;font.pixelSize:21}
                            }
                        }
                    }
                }
                Txt {
                    Layout.fillWidth:true;color:mint;font.weight:Font.DemiBold
                    text:diagnosticTab===0?label(db.active)+"   /   "+(report.count||0)+" DLL   ·   BepInEx/plugins":
                        "BepInEx/LogOutput.log"+(logData.time?"   /   "+logData.time:"")
                }
                Txt {
                    Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                    text:diagnosticTab===0?t("Checks the loader, duplicate DLL names and known catalog requirements. No files are changed.",
                        "Проверка загрузчика, повторяющихся имён DLL и зависимостей из каталога. Файлы не изменяются."):
                        t("Local log only. Entries may be from another pack. Up to 100 newest matches per tab.",
                        "Локальный журнал может относиться к другой сборке. До 100 последних записей на вкладке.")+
                        (logData.partial?t(" Last 1 MiB only."," Только последний 1 МиБ."):"")
                }
                ListView {
                    id:checks;Layout.fillHeight:true;Layout.fillWidth:true;spacing:8;clip:true
                    boundsBehavior:Flickable.StopAtBounds
                    model:diagnosticTab===0?findings:(logData.events||[]).filter(e=>e.kind===(diagnosticTab===1?"error":"warning"))
                    onModelChanged:positionViewAtBeginning()
                    ScrollBar.vertical:ScrollBar {}
                    Txt {
                        visible:checks.count===0;anchors.centerIn:parent;width:parent.width-32
                        color:muted;wrapMode:Text.Wrap;horizontalAlignment:Text.AlignHCenter
                        text:diagnosticTab===0?t("No issues found by these checks.","Проверка не выявила проблем."):
                            logData.status==="missing"?t("No log yet. Run the game with BepInEx, then scan again.","Журнал не найден. Запустите игру с BepInEx и повторите проверку."):
                            logData.status!=="ok"?t("Cannot read the log. Close the game and retry.","Не удалось прочитать журнал. Закройте игру и повторите проверку."):
                            t("No matching lines in the displayed log entries.","В показанных записях совпадений нет.")
                    }
                    delegate:Card {
                        id:issue
                        required property var modelData
                        readonly property string kind:modelData.kind
                        width:checks.width-10;height:issueBody.implicitHeight+26
                        ColumnLayout {
                            id:issueBody;x:15;y:13;width:parent.width-30;spacing:7
                            RowLayout {
                                Layout.fillWidth:true
                                Txt {
                                    Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;font.bold:true
                                    color:issue.kind==="warning"?themed("#f9c780"):themed("#ffaaa2")
                                    text:({duplicate:t("Possible duplicate","Возможный дубликат"),dependency:t("Missing dependency","Нет зависимости"),
                                        loader:t("Loader missing or incomplete","Загрузчик отсутствует или повреждён"),
                                        warning:t("Warning","Предупреждение"),error:t("Error","Ошибка")})[issue.kind]+
                                        (issue.modelData.name?"   /   "+issue.modelData.name:"")
                                }
                                Btn {
                                    visible:diagnosticTab===0;implicitHeight:30
                                    text:issue.kind==="dependency"?t("Find mod","Найти мод"):t("My mods","Мои моды")
                                    onClicked:{
                                        if(issue.kind==="dependency"){
                                            findMod.text=issue.modelData.detail;browserFilter=0;send("catalog")
                                        } else go("home")
                                    }
                                }
                            }
                            Txt {
                                Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone
                                text:issue.kind==="dependency"?t("Enable or install ","Включите или установите ")+issue.modelData.detail:issue.modelData.detail
                            }
                            Txt {
                                visible:issue.kind==="duplicate";Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                                text:t("Compare these files before disabling a copy. Shared libraries can have the same name.",
                                    "Сравните файлы, прежде чем отключать копию. Имена общих библиотек могут совпадать.")
                            }
                        }
                    }
                }
            }
            ListView {
                id:list;Layout.fillWidth:true;Layout.fillHeight:true;clip:true;spacing:8;boundsBehavior:Flickable.StopAtBounds
                visible:page!=="home" && page!=="add" && page!=="diagnostics"
                property bool packs:page==="packs" || page==="trash"
                model:page==="packs"?db.packs||[]:page==="trash"?db.trash||[]:page==="assets"?db.assets||[]:
                    page==="catalog"?browse(db.catalog||[],findMod.text,browserFilter,browserOrder):
                    (db.catalog||[]).filter(m=>page==="preview"?m.included:page==="updates" && m.enabled)
                onModelChanged:positionViewAtBeginning()
                ScrollBar.vertical:ScrollBar {}
                Btn {anchors.centerIn:parent;visible:!list.count && page==="catalog";text:t("No matches · Reset filters","Ничего не найдено · Сбросить")
                    onClicked:{findMod.clear();browserFilter=0}}
                Txt {anchors.centerIn:parent;visible:!list.count && page!=="catalog";color:muted;text:t("Nothing to show","Список пуст")}
                delegate:Card {
                    id:row
                    required property var modelData
                    required property int index
                    property var m:modelData
                    property bool active:page==="packs" && m.name===db.active
                    width:list.width-10;height:body.implicitHeight+26;border.color:active?themed("#387a6a"):edge
                    ColumnLayout {
                        id:body;x:15;y:13;width:parent.width-30;spacing:6
                        RowLayout {
                            Layout.fillWidth:true
                            Txt {text:(row.active?"●   ":"")+(list.packs?label(row.m.name):row.m.name);elide:Text.ElideNone;wrapMode:Text.Wrap;Layout.minimumWidth:0;font.pixelSize:16;font.bold:true;Layout.fillWidth:true;color:row.active?mint:themed("#eaf2fa")}
                            Txt {visible:!!row.m.version;color:mint;text:page==="preview"?(row.m.previewVersion||""):(row.m.installed && row.m.status==="update"?row.m.installed+"  →  ":"")+(row.m.version||"")}
                            Btn {visible:page==="catalog" || page==="updates";text:t("Details","Подробнее");implicitHeight:30;onClicked:inspectMod(row.m)}
                            Btn {visible:!!row.m.source;text:"GitHub  ↗";flatStyle:true;implicitHeight:28;onClicked:Qt.openUrlExternally(row.m.source)}
                            Btn {visible:page==="assets";text:t("Import","Импорт");onClicked:ask(text,row.m.url,"asset",index)}
                            Btn {visible:page==="trash";text:t("Restore","Вернуть");onClicked:ask(text,label(row.m.name),"restore",row.m.key,label(row.m.name),true)}
                            Btn {visible:page==="packs";enabled:!row.active;text:row.active?t("Active","Активна"):t("Switch","Включить");primary:!row.active;onClicked:send("switch",row.m.name)}
                            Btn {visible:["catalog","updates"].includes(page) && row.m.status!=="setup";implicitHeight:30
                                text:({install:t("Install","Установить"),update:t("Update","Обновить"),ok:t("Current","Актуально"),local:t("Local copy","Локальная копия")})[row.m.status]||""
                                enabled:["install","update"].includes(row.m.status);primary:enabled;onClicked:install([row.m],row.m.name)}
                            Btn {visible:page==="catalog" && row.m.status==="setup";text:"FSR";onClicked:setup("FSR")}
                            Btn {visible:page==="catalog" && row.m.status==="setup";text:"DLSS + FSR";onClicked:setup("DLSS")}
                        }
                        Txt {visible:page!=="assets";Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                            text:list.packs?(row.m.mods||t("Empty pack","Пустая сборка")):((ru?row.m.ru:row.m.description)||"")+
                            (row.m.requires && row.m.requires.length?t("   •   Requires: ","   •   Требуется: ")+row.m.requires.join(", "):"")}
                        Txt {visible:page==="catalog";Layout.fillWidth:true;font.pixelSize:12;color:themed("#95dacf");text:"@"+(row.m.author||"")+"   ·   "+(row.m.asset||"")}
                        Txt {visible:page==="preview";Layout.fillWidth:true;font.pixelSize:12;color:themed("#84b4c3");text:(row.m.source||"").replace("https://github.com/","")+"   /   "+(row.m.previewAsset||"")}
                        RowLayout {
                            visible:page==="packs";Layout.topMargin:5
                            Btn {text:"↑";enabled:index>0;onClicked:send("order",row.m.name,-1)}
                            Btn {text:"↓";enabled:index<list.count-1;onClicked:send("order",row.m.name,1)}
                            Btn {text:t("Rename","Название");onClicked:ask(text,label(row.m.name),"rename",row.m.name,label(row.m.name),true)}
                            Btn {text:t("Clone","Копия");onClicked:ask(text,label(row.m.name),"clone",row.m.name,"",true)}
                            Btn {text:t("Share","Поделиться");onClicked:{exporting=row.m.name;send("share",row.m.name)}}
                            Item {Layout.fillWidth:true}
                            Btn {text:t("Delete","Удалить");danger:true;enabled:!row.active;onClicked:ask(text,label(row.m.name),"delete",row.m.name)}
                        }
                    }
                }
            }
            RowLayout {
                visible:page==="preview"
                Field {text:packName;onTextEdited:packName=text;maximumLength:48;Layout.fillWidth:true}
                Btn {text:t("Cancel","Отмена");onClicked:go("packs")}
                Btn {text:db.ready?t("Download pack","Скачать сборку"):t("Install BepInEx first","Требуется BepInEx");primary:true;enabled:!!db.ready && packName.trim()!=="";onClicked:send("pack",packName.trim())}
            }
            RowLayout {
                visible:page==="home"
                Btn {text:t("Manage modpacks","Управление сборками");enabled:!!db.valid;onClicked:go("packs")}
                Item {Layout.fillWidth:true}
                Btn {text:db.ready?t("▶   Play via Steam","▶   Играть в Steam"):t("Install BepInEx","Установить BepInEx");primary:true;enabled:!!db.valid
                    onClicked:db.ready?Qt.openUrlExternally("steam://run/2168680"):ask(text,t("Install BepInEx 5.4.23.6 x64 only?","Установить только BepInEx 5.4.23.6 x64?"),"loader")}
            }
            Txt {Layout.fillWidth:true;visible:!!note && !backend.busy;text:message(note);color:failed?themed("#ffac98"):mint;wrapMode:Text.Wrap;maximumLineCount:3}
        }
    }
    property int diagnosticTab:0
    readonly property var report:db.report||({})
    readonly property var findings:report.issues||[]
    readonly property var logData:report.log||({})
    MouseArea {anchors.fill:parent;visible:toggling;acceptedButtons:Qt.AllButtons}
    // Block input without switching the underlying controls to their disabled appearance.
    Popup {
        visible:silentOperation
        width:win.width;height:win.height;padding:0
        modal:true;dim:false;focus:true
        background:null;closePolicy:Popup.NoAutoClose
    }
    component Meter: Rectangle {
        id:bar
        property real fraction:0
        property bool unknown:false
        property color tint:mint
        Layout.fillWidth:true;implicitHeight:9;radius:height/2;color:themed("#2b3b4b");clip:true
        Rectangle {
            width:parent.width*(bar.unknown?0.27:Math.min(1,Math.max(0,bar.fraction)))
            height:parent.height;radius:parent.radius;color:bar.tint
            x:bar.unknown?sweep.x:0
        }
        Item {
            id:sweep
            NumberAnimation on x {
                from:-bar.width*0.27;to:bar.width;duration:1150;loops:Animation.Infinite
                running:bar.visible && bar.unknown
            }
        }
    }
    Rectangle {
        id:overlay
        anchors.fill:parent;visible:(backend.busy && !toggling && !silentOperation) || (testing && previewTransfer);color:"#b5090f15"
        readonly property var job:win.transfer
        readonly property bool known:job.total>0
        readonly property real fraction:known?Math.min(1,job.received/job.total):0
        readonly property bool checking:job.phase==="check"
        readonly property int completed:job.index-(job.phase==="verified"?0:1)
        BusyIndicator {anchors.centerIn:parent;running:visible;visible:overlay.job.phase===""}
        Card {
            visible:overlay.job.phase!==""
            anchors.centerIn:parent;width:Math.min(490,parent.width-48);height:details.implicitHeight+48
            ColumnLayout {
                id:details;x:24;y:24;width:parent.width-48;spacing:11
                RowLayout {
                    Txt {
                        Layout.fillWidth:true;font.pixelSize:19;font.bold:true
                        text:({download:t("Downloading","Загрузка"),cache:t("Checking cache","Проверка кэша"),
                            verify:t("Verifying SHA-256","Проверка SHA-256"),verified:t("File verified","Файл проверен"),
                            check:t("Checking releases","Проверка релизов"),install:t("Installing","Установка")})[overlay.job.phase]||""
                    }
                    Txt {color:mint;font.pixelSize:18;font.bold:true;text:overlay.known?Math.floor(overlay.fraction*100)+"%":""}
                }
                Txt {
                    Layout.fillWidth:true;color:muted;elide:Text.ElideMiddle
                    text:overlay.job.file;visible:!!text
                }
                Meter {unknown:!overlay.known;fraction:overlay.fraction}
                RowLayout {
                    visible:overlay.known || overlay.job.phase==="download" || overlay.job.count>1
                    Txt {
                        Layout.fillWidth:true;color:muted;font.pixelSize:13
                        text:overlay.checking?overlay.job.received+" / "+overlay.job.total:
                            sizeText(overlay.job.received)+(overlay.known?" / "+sizeText(overlay.job.total):"")
                    }
                    Txt {
                        visible:overlay.job.count>1;color:muted;font.pixelSize:13
                        text:t("File ","Файл ")+overlay.job.index+" / "+overlay.job.count
                    }
                }
                RowLayout {
                    visible:overlay.job.count>1;Layout.topMargin:8
                    Txt {Layout.fillWidth:true;text:t("Verified files","Проверено файлов");font.weight:Font.DemiBold}
                    Txt {color:themed("#92c4ff");text:overlay.completed+" / "+overlay.job.count}
                }
                Meter {visible:overlay.job.count>1;implicitHeight:6;tint:themed("#92c4ff");fraction:overlay.completed/overlay.job.count}
            }
        }
    }
    DropArea {
        anchors.fill:parent
        enabled:!!db.ready && !backend.busy && !prompt.visible && !guide.visible && !settings.visible && !detailsPanel.visible && !picker.visible && !receive.visible && !shareBox.visible
        onEntered:drag=>{drag.accepted=!!localDrop(drag.urls)}
        onDropped:drop=>{
            const file=localDrop(drop.urls)
            if(!file || !(drop.supportedActions & Qt.CopyAction)) {drop.accepted=false;return}
            drop.accept(Qt.CopyAction)
            ask(t("Import disabled mod?","Импортировать отключённый мод?"),
                file.split(/[\\/]/).pop()+"\n\n"+t("Only import files you trust. Enable it later in My mods.","Используйте проверенные файлы. Включите мод в разделе «Мои моды»."),"local",file)
        }
        Rectangle {
            anchors.fill:parent;anchors.margins:12;visible:parent.containsDrag
            color:scheme.id==="default"?"#ee101a26":panel;radius:14;border.color:mint;border.width:2
            Txt {anchors.centerIn:parent;color:mint;font.pixelSize:22;text:t("Drop to import a disabled mod","Отпустите для импорта отключённого мода")}
        }
    }
    Popup {
        id:detailsPanel;anchors.centerIn:parent;modal:true;padding:22;width:Math.min(620,win.width-70)
        height:Math.min(win.height-50,content.implicitHeight+footer.implicitHeight+70)
        property var mod:({})
        readonly property var localMod:(db.mods||[]).find(m=>m.name===mod.name)
        onOpened:scroll.contentY=0
        background:Card {}
        enter:Transition {NumberAnimation {property:"opacity";from:0;to:1;duration:140}}
        contentItem:ColumnLayout {
            spacing:12
            Flickable {
                id:scroll;Layout.fillHeight:true;Layout.fillWidth:true;clip:true;contentHeight:content.implicitHeight
                boundsBehavior:Flickable.StopAtBounds
                ScrollBar.vertical:ScrollBar {}
                ColumnLayout {
                    id:content;width:scroll.width-14;spacing:12
                    property var m:detailsPanel.mod
                    component Paragraph: Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone}
                    Paragraph {text:content.m.name||"";font.bold:true;font.pixelSize:22}
                    Paragraph {color:mint;visible:!!content.m.source;text:"@"+(content.m.author||"")+"   /   "+(content.m.version||"")}
                    Paragraph {text:(ru?content.m.ru:content.m.description)||t("Local plugin","Локальный мод")}
                    Paragraph {color:muted;visible:!!detailsPanel.localMod
                        text:t("Installed: ","Установлено: ")+(detailsPanel.localMod?.version||"—")+"   ·   "+(detailsPanel.localMod?linked(detailsPanel.localMod):"")}
                    Paragraph {color:muted;visible:!!content.m.source
                        text:t("Requires: ","Зависимости: ")+((content.m.requires||[]).join(", ")||t("None listed","Не указаны"))}
                    Paragraph {text:content.m.asset||content.m.leaf||"";color:themed("#94bad0");font.pixelSize:13}
                    RowLayout {
                        visible:!!content.m.source && content.m.status!=="setup" && content.m.status!=="local"
                        Btn {text:t("Versions","Версии");onClicked:{detailsPanel.close();send("versions",content.m.name)}}
                        Btn {
                            visible:!!content.m.previous
                            text:t("Roll back to ","Откатить до ")+(content.m.previous||"")
                            onClicked:{
                                detailsPanel.close()
                                ask(t("Restore previous version?","Вернуть предыдущую версию?"),
                                    label(db.active)+"   /   "+content.m.name+"\n"+content.m.installed+"  →  "+content.m.previous+
                                    t("\n\nRestore plugin files from this pack’s local backup. Settings stay unchanged.",
                                      "\n\nВосстановить файлы мода из резервной копии этой сборки. Настройки не изменятся."),
                                    "rollback",content.m.name,content.m.previous)
                            }
                        }
                    }
                    Caption {visible:!!content.m.source;text:t("RELEASE NOTES","ИЗМЕНЕНИЯ")}
                    Paragraph {visible:!!content.m.source;text:content.m.notes||t("No notes loaded. Open the GitHub release for more information.","Нет описания. Подробности доступны на странице релиза GitHub.")}
                }
            }
            RowLayout {
                id:footer;Layout.fillWidth:true
                Btn {visible:!!content.m.source;text:"GitHub ↗";flatStyle:true;onClicked:Qt.openUrlExternally(content.m.source)}
                Btn {visible:!!content.m.release;text:t("Release ↗","Релиз ↗");flatStyle:true;onClicked:Qt.openUrlExternally(content.m.release)}
                Item {Layout.fillWidth:true}
                Btn {text:t("Close","Закрыть");onClicked:detailsPanel.close()}
                Btn {visible:["install","update"].includes(content.m.status);primary:true
                    text:content.m.status==="install"?t("Install","Установить"):t("Update","Обновить")
                    onClicked:{detailsPanel.close();install([content.m],content.m.name)}}
            }
        }
    }
    Popup {
        id:picker;anchors.centerIn:parent;modal:true;padding:22;width:620
        height:Math.min(win.height-50,184+(db.warning?32:0)+Math.min(5,(db.versions||[]).length)*72)
        readonly property var mod:(db.catalog||[]).find(m=>m.name===db.versionMod)||({})
        onOpened:choices.positionViewAtBeginning()
        background:Card {}
        contentItem:ColumnLayout {
            spacing:12
            RowLayout {
                Txt {Layout.fillWidth:true;font.pixelSize:20;font.bold:true;text:db.versionMod||""}
                Btn {text:t("Close","Закрыть");onClicked:picker.close()}
            }
            Txt {Layout.fillWidth:true;color:mint;text:label(db.active)+"   ·   "+(picker.mod.installed?t("Installed: ","Установлено: ")+picker.mod.installed:t("Not installed","Не установлен"))}
            Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                text:(db.versions||[]).length===1?t("Only one matching release is available.","Доступен только один подходящий релиз."):
                    t("Stable releases with matching files and SHA-256 checksums. Update all can replace an older version.",
                       "Стабильные релизы с подходящими файлами и SHA-256. «Обновить всё» может заменить старую версию.")}
            Txt {Layout.fillWidth:true;visible:!!db.warning;color:themed("#f9c780");text:message(db.warning||"")}
            ListView {
                id:choices;Layout.fillHeight:true;Layout.fillWidth:true;clip:true;spacing:7
                model:db.versions||[]
                ScrollBar.vertical:ScrollBar {}
                delegate:Card {
                    required property var modelData
                    width:choices.width-10;height:64;color:scheme.light?surfaces.button:themed("#101a26")
                    RowLayout {
                        anchors.fill:parent;anchors.margins:12;spacing:10
                        ColumnLayout {
                            Layout.fillWidth:true;Layout.minimumWidth:0;spacing:3
                            Txt {font.bold:true;text:modelData.version;color:mint}
                            Txt {Layout.fillWidth:true;Layout.minimumWidth:0;text:modelData.asset;color:muted;font.pixelSize:12}
                        }
                        Btn {text:t("Release ↗","Релиз ↗");flatStyle:true;onClicked:Qt.openUrlExternally(modelData.url.split("/download/")[0]+"/tag/"+modelData.url.split("/").slice(-2)[0])}
                        Btn {
                            readonly property bool current:backend.sameVersion(picker.mod.installed||"",modelData.version)
                            enabled:!current;primary:!current;text:current?t("Installed","Установлено"):t("Install","Установить")
                            onClicked:{picker.close();install([Object.assign({},picker.mod,{version:modelData.version})],modelData.name,modelData.version)}
                        }
                    }
                }
            }
        }
    }
    Popup {
        id:shareBox;anchors.centerIn:parent;modal:true;padding:23;width:590
        property bool exact:true
        property bool copied:false
        readonly property var pack:db.sharing||({})
        readonly property string code:(exact?pack.exact:pack.current)||""
        onOpened:copied=false
        onCodeChanged:copied=false
        background:Card {}
        contentItem:ColumnLayout {
            spacing:13
            Txt {font.bold:true;font.pixelSize:21;Layout.fillWidth:true;text:t("Share pack","Поделиться сборкой")+"  /  "+label(exporting)}
            Txt {Layout.fillWidth:true;color:mint;wrapMode:Text.Wrap;elide:Text.ElideNone
                text:(shareBox.pack.mods||[]).join("  ·  ")||t("No enabled catalog plugins to share.","Нет активных модов из каталога.")}
            Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                text:t("Only the pack name, catalog mods and optional versions are shared. No files, settings or imports are uploaded.",
                       "Код содержит название сборки, моды из каталога и при желании их версии. Файлы, настройки и локальные моды не отправляются.")}
            Txt {visible:!!shareBox.pack.excluded;color:themed("#f9c780");text:t("Excluded plugins: ","Исключено модов: ")+(shareBox.pack.excluded||0)}
            RowLayout {
                visible:!!shareBox.pack.current
                Btn {text:t("Match versions","Исходные версии");Layout.fillWidth:true;primary:shareBox.exact;enabled:!!shareBox.pack.exact;onClicked:shareBox.exact=true}
                Btn {text:t("Current catalog","Версии каталога");Layout.fillWidth:true;primary:!shareBox.exact;onClicked:shareBox.exact=false}
            }
            Txt {visible:!!shareBox.pack.current && !shareBox.pack.exact;Layout.fillWidth:true;wrapMode:Text.Wrap;color:themed("#f9c780")
                text:t("A version or dependency is missing. Share the catalog versions instead.","Не найдена версия или зависимость. Доступны версии каталога.")}
            TextArea {
                id:outgoing;visible:!!text;readOnly:true;selectByMouse:true;Layout.fillWidth:true;Layout.minimumWidth:0
                text:shareBox.code;font.family:"Consolas";font.pixelSize:14;color:mint;padding:12
                wrapMode:TextEdit.WrapAnywhere;textFormat:TextEdit.PlainText
                background:Rectangle {color:scheme.light?surfaces.input:themed("#0f161f");border.color:edge;radius:8}
            }
            RowLayout {
                Btn {text:t("Export JSON","Экспорт JSON");flatStyle:true;onClicked:{shareBox.close();jsonOut.open()}
                    ToolTip.visible:hovered;ToolTip.text:t("Legacy format: names only","Старый формат: только названия")}
                Item {Layout.fillWidth:true}
                Btn {text:t("Close","Закрыть");onClicked:shareBox.close()}
                Btn {text:shareBox.copied?t("Copied","Скопировано"):t("Copy code","Копировать код");primary:true;enabled:!!shareBox.code
                    onClicked:{outgoing.selectAll();outgoing.copy();shareBox.copied=true}}
            }
        }
    }
    Popup {
        id:receive;anchors.centerIn:parent;modal:true;padding:23;width:590
        property bool current:false
        property string problem:""
        onOpened:codeField.forceActiveFocus()
        background:Card {}
        contentItem:ColumnLayout {
            spacing:14
            Txt {text:t("Import pack","Импорт сборки");font.bold:true;font.pixelSize:21}
            Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted
                text:t("Paste a DNL code or open a JSON file. Review the mods before downloading. Your active pack stays unchanged.",
                       "Вставьте код DNL или откройте JSON. Перед скачиванием проверьте список модов. Активная сборка не изменится.")}
            RowLayout {
                ScrollView {
                    Layout.fillWidth:true;Layout.minimumWidth:0;Layout.preferredHeight:84;clip:true
                    ScrollBar.horizontal.policy:ScrollBar.AlwaysOff
                    TextArea {
                        id:codeField;placeholderText:"DNL1-…";selectByMouse:true;font.family:"Consolas";padding:10
                        color:themed("#ecf2fa");placeholderTextColor:muted;wrapMode:TextEdit.WrapAnywhere;textFormat:TextEdit.PlainText
                        background:Rectangle {color:scheme.light?surfaces.input:themed("#0f161f");border.color:codeField.activeFocus?mint:edge;radius:8}
                        onTextChanged:receive.problem=""
                        Keys.onReturnPressed:event=>{if(previewCode.enabled) previewCode.click();event.accepted=true}
                    }
                }
                Btn {text:t("Paste","Вставить");onClicked:{codeField.selectAll();codeField.paste()}}
            }
            Btn {flatStyle:true;text:(receive.current?"✓  ":"○  ")+t("Use current versions instead","Заменить версии на текущие из каталога")
                onClicked:receive.current=!receive.current}
            Txt {visible:!!receive.problem;Layout.fillWidth:true;color:themed("#ffaaa2");wrapMode:Text.Wrap;text:message(receive.problem)}
            RowLayout {
                Btn {text:t("Import JSON","Импорт JSON");flatStyle:true;onClicked:{receive.close();jsonIn.open()}}
                Item {Layout.fillWidth:true}
                Btn {text:t("Cancel","Отмена");onClicked:receive.close()}
                Btn {id:previewCode;primary:true;text:t("Preview","Просмотр");enabled:!!codeField.text.trim() && codeField.length<=1024
                    onClicked:{receive.close();send("code",codeField.text.trim(),receive.current?"current":"exact")}}
            }
        }
    }
    FolderDialog {
        id:folder
        onAccepted:{settings.problem="";settings.scanning=true;send("folder",backend.local(selectedFolder))}
    }
    FileDialog {id:jsonIn;nameFilters:["Modpack (*.json)"];onAccepted:send("preview",backend.local(selectedFile))}
    FileDialog {id:jsonOut;fileMode:FileDialog.SaveFile;defaultSuffix:"json";nameFilters:["Modpack (*.json)"];onAccepted:send("export",exporting,backend.local(selectedFile))}
    FileDialog {id:localFile;nameFilters:["Plugins (*.dll *.zip)"];onAccepted:send("local",backend.local(selectedFile))}
    Popup {
        id:settings;anchors.centerIn:parent;modal:true;width:Math.min(560,win.width-70);padding:24
        closePolicy:Popup.NoAutoClose;focus:true
        property string problem:""
        property bool scanning:false
        readonly property var languages:[{code:"ENG",name:"English"},{code:"RUS",name:"Русский"}]
        onOpened:problem=""
        background:Card {}
        contentItem:ColumnLayout {
            spacing:14
            Keys.onEscapePressed:event=>{if(!backend.busy) settings.close();event.accepted=true}
            Txt {text:t("Settings","Настройки");font.bold:true;font.pixelSize:22;Layout.fillWidth:true}
            Txt {text:t("Game folder","Папка игры");font.bold:true;Layout.fillWidth:true}
            Txt {
                Layout.fillWidth:true;Layout.minimumWidth:0;color:muted;elide:Text.ElideMiddle
                text:backend.path||t("Select Nuclear Option folder","Выберите папку Nuclear Option")
            }
            RowLayout {
                Layout.fillWidth:true
                Btn {text:t("Browse","Обзор");enabled:!backend.busy;onClicked:folder.open()}
                Btn {
                    text:t("Scan again","Сканировать снова");enabled:!!backend.path && !backend.busy
                    onClicked:{settings.problem="";settings.scanning=true;send("scan")}
                }
            }
            Txt {
                visible:!!settings.problem;Layout.fillWidth:true;color:themed("#ffaaa2")
                wrapMode:Text.Wrap;elide:Text.ElideNone;text:message(settings.problem)
            }
            Txt {text:t("Language","Язык");font.bold:true;Layout.fillWidth:true;Layout.topMargin:4}
            ComboBox {
                id:languageChoice;Layout.fillWidth:true;implicitHeight:37
                model:settings.languages;textRole:"name"
                currentIndex:settings.languages.findIndex(language=>language.code===(ru?"RUS":"ENG"))
                Accessible.name:t("Language","Язык")
                onActivated:index=>{
                    ru=settings.languages[index].code==="RUS"
                    backend.language(ru,false)
                }
                Connections {
                    target:win
                    function onRuChanged() {
                        languageChoice.currentIndex=settings.languages.findIndex(language=>language.code===(ru?"RUS":"ENG"))
                    }
                }
                contentItem:Txt {
                    text:languageChoice.displayText;leftPadding:12;rightPadding:32
                    verticalAlignment:Text.AlignVCenter
                }
                indicator:Txt {
                    x:languageChoice.width-width-12;y:(languageChoice.height-height)/2
                    text:"▾";color:muted
                }
                background:Rectangle {
                    radius:8;color:scheme.light?surfaces.input:themed("#0f161f");border.color:languageChoice.activeFocus||languageChoice.hovered?mint:edge
                }
                delegate:ItemDelegate {
                    required property var modelData
                    required property int index
                    width:languageChoice.width
                    contentItem:Txt {text:modelData.name;leftPadding:12}
                    background:Rectangle {color:languageChoice.highlightedIndex===index?(scheme.light?surfaces.hover:themed("#2c3b4b")):panel}
                }
                popup:Popup {
                    y:languageChoice.height+4;width:languageChoice.width;padding:1
                    implicitHeight:contentItem.implicitHeight+2
                    contentItem:ListView {
                        implicitHeight:contentHeight;model:languageChoice.popup.visible?languageChoice.delegateModel:null
                        currentIndex:languageChoice.highlightedIndex;clip:true
                    }
                    background:Rectangle {color:panel;border.color:edge;radius:8}
                }
            }
            Txt {text:t("Appearance","Оформление");font.bold:true;Layout.fillWidth:true;Layout.topMargin:4}
            Txt {text:t("Color scheme","Цветовая схема");Layout.fillWidth:true}
            ComboBox {
                id:schemeChoice;Layout.fillWidth:true;implicitHeight:37
                model:win.schemes;textRole:"name"
                currentIndex:win.schemes.findIndex(item=>item.id===win.scheme.id)
                Accessible.name:t("Color scheme","Цветовая схема")
                onActivated:index=>{
                    win.schemeId=win.schemes[index].id
                    backend.saveColorScheme(win.schemeId)
                }
                contentItem:RowLayout {
                    spacing:8
                    Txt {text:schemeChoice.displayText;Layout.fillWidth:true;Layout.leftMargin:12}
                    PaletteSwatches {
                        colors:[win.scheme.colors[0],win.scheme.colors[2],win.scheme.colors[6],win.scheme.colors[8]]
                        Layout.rightMargin:32
                    }
                }
                indicator:Txt {
                    x:schemeChoice.width-width-12;y:(schemeChoice.height-height)/2
                    text:"▾";color:muted
                }
                background:Rectangle {
                    radius:8;color:scheme.light?surfaces.input:themed("#0f161f");border.color:schemeChoice.activeFocus||schemeChoice.hovered?mint:edge
                }
                delegate:ItemDelegate {
                    required property var modelData
                    required property int index
                    width:schemeChoice.width
                    contentItem:RowLayout {
                        spacing:8
                        Txt {text:modelData.name;Layout.fillWidth:true;Layout.leftMargin:12}
                        PaletteSwatches {
                            colors:[modelData.colors[0],modelData.colors[2],modelData.colors[6],modelData.colors[8]]
                            Layout.rightMargin:12
                        }
                    }
                    background:Rectangle {color:schemeChoice.highlightedIndex===index?(scheme.light?surfaces.hover:themed("#2c3b4b")):panel}
                }
                popup:Popup {
                    y:schemeChoice.height+4;width:schemeChoice.width;padding:1
                    implicitHeight:Math.min(260,contentItem.contentHeight+2)
                    contentItem:ListView {
                        model:schemeChoice.popup.visible?schemeChoice.delegateModel:null
                        currentIndex:schemeChoice.highlightedIndex;clip:true
                        ScrollBar.vertical:ScrollBar {}
                    }
                    background:Rectangle {color:panel;border.color:edge;radius:8}
                }
            }
            RowLayout {
                Layout.fillWidth:true
                Txt {text:t("Window decoration","Оформление окна");Layout.fillWidth:true}
                Btn {
                    text:t("Integrated","Встроенное");primary:decoration.integrated
                    enabled:decoration.supported
                    onClicked:decoration.setIntegrated(true)
                }
                Btn {
                    text:t("Native","Системное");primary:!decoration.integrated
                    onClicked:decoration.setIntegrated(false)
                }
            }
            RowLayout {
                Layout.fillWidth:true
                Item {Layout.fillWidth:true}
                Btn {text:t("Close","Закрыть");enabled:!backend.busy;onClicked:settings.close()}
            }
        }
    }
    Popup {
        id:prompt;anchors.centerIn:parent;modal:true;width:475;padding:24
        property string heading;property string body;property string op;property string arg;property bool edit
        background:Card {}
        contentItem:ColumnLayout {
            spacing:16
            Txt {text:prompt.heading;font.bold:true;font.pixelSize:20;Layout.fillWidth:true}
            Txt {text:prompt.body;Layout.fillWidth:true;wrapMode:Text.Wrap;elide:Text.ElideNone;color:muted}
            Field {id:entry;visible:prompt.edit;Layout.fillWidth:true}
            RowLayout {
                Item {Layout.fillWidth:true}
                Btn {text:prompt.op==="removeMod"?t("No","Нет"):t("Cancel","Отмена");onClicked:prompt.close()}
                Btn {text:prompt.op==="removeMod"?t("Yes","Да"):t("Continue","Продолжить");danger:prompt.op==="removeMod";primary:!danger;enabled:!prompt.edit || !!entry.text.trim()
                    onClicked:{
                        prompt.close()
                        if(["new","clone","github"].includes(prompt.op)) send(prompt.op,entry.text.trim(),prompt.arg)
                        else send(prompt.op,prompt.arg,entry.text.trim())
                    }}
            }
        }
    }
    Popup {
        id:guide;anchors.centerIn:parent;modal:true;width:510;padding:26;closePolicy:Popup.NoAutoClose
        background:Card {}
        contentItem:ColumnLayout {
            spacing:18
            RowLayout {
                Txt {text:t("Quick guide","Инструкция");font.pixelSize:22;font.bold:true;Layout.fillWidth:true}
                Btn {text:"ENG";primary:!ru;onClicked:ru=false}
                Btn {text:"РУС";primary:ru;onClicked:ru=true}
            }
            Txt {Layout.fillWidth:true;wrapMode:Text.Wrap;lineHeight:1.25
                text:t("1. Close Nuclear Option and select its game folder in Settings.\n\n2. Install BepInEx if needed. No mods are included.\n\n3. Use Add mods for the catalog, GitHub or local files. Enable imported mods in My mods.\n\n4. Open Modpacks to clone your current setup or preview the dunlun pack. Switch to a new pack before playing.",
                       "1. Закройте Nuclear Option и выберите папку игры в настройках.\n\n2. Если нужно, установите BepInEx без модов.\n\n3. В разделе «Добавить моды» выберите каталог, GitHub или файл. Включите мод в разделе «Мои моды».\n\n4. В разделе «Сборки» создайте копию или просмотрите сборку dunlun. Переключитесь на новую сборку перед игрой.")}
            Btn {text:t("Got it","Понятно");primary:true;Layout.alignment:Qt.AlignRight;onClicked:{backend.language(ru,true);guide.close()}}
        }
    }
}
