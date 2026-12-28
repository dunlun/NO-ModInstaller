#include "Engine.h"
#include "AppPaths.h"
#include "BuildVersion.h"
#include "Languages.h"
#include "WindowDecoration.h"
#include <QtConcurrent>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QQuickWindow>
#include <QQuickItem>
#include <QQmlExpression>
#include <QQuickStyle>
#include <QGuiApplication>
#include <QColor>
#include <QDesktopServices>
#include <windows.h>
#include "miniz.h"
using namespace fs;

static QString detect() {
    auto steam=QSettings("HKEY_CURRENT_USER\\Software\\Valve\\Steam",QSettings::NativeFormat).value("SteamPath").toString();
    if(steam.isEmpty()) return {};
    QStringList roots{steam};
    QFile file(steam+"/steamapps/libraryfolders.vdf");
    if(file.open(QIODevice::ReadOnly)) {
        auto it=QRegularExpression("\"path\"\\s*\"([^\"]+)\"").globalMatch(QString::fromUtf8(file.readAll()));
        while(it.hasNext()) roots<<it.next().captured(1).replace("\\\\","\\");
    }
    for(auto root:roots) {
        QString path=QDir::fromNativeSeparators(root)+"/steamapps/common/Nuclear Option";
        if(QFile::exists(path+"/NuclearOption.exe")) return path;
    }
    return {};
}
static QString logFile() {return QDir::tempPath()+"/opencode/no-qt-test.log";}
static void logLine(QString line) {
    QFile file(logFile());
    if(file.open(QIODevice::Append)) file.write(line.toUtf8()+"\n");
}
static QByteArray sampleZip(const char *filename) {
    mz_zip_archive z{};
    require(mz_zip_writer_init_heap(&z,0,0),"ZIP fixture");
    auto cleanup=qScopeGuard([&]{mz_zip_writer_end(&z);});
    void *p=nullptr;size_t n=0;
    require(mz_zip_writer_add_mem(&z,filename,"sample",6,0) && mz_zip_writer_finalize_heap_archive(&z,&p,&n),"ZIP fixture data");
    QByteArray data(static_cast<const char*>(p),n);
    mz_free(p);return data;
}
static void offlineTests(QString root) {
    {
        QSettings prefs(root+"/language.ini",QSettings::IniFormat);
        prefs.setValue("Language","RUS");
        Languages languages(&prefs);
        require(languages.code()=="ru" && prefs.value("Language")=="ru" &&
                QCoreApplication::translate("Main","Language")=="Язык","Russian pack or preference migration failed");
        require(QCoreApplication::translate("Main","Missing translation")=="Missing translation",
                "Untranslated text did not fall back to English");
        languages.select("en");
        languages.save();
        require(prefs.value("Language")=="en" && QCoreApplication::translate("Main","Language")=="Language",
                "English switch or persistence failed");
        logLine("Translation loading, migration, fallback and switching passed");
    }
    auto release=[](QString tag,bool beta=true,bool draft=false){
        Object asset{{"name","DML-Setup.exe"},{"digest","sha256:"+QString(64,'a')},{"size",100}};
        auto zip=asset;zip["name"]="DML-Portable.zip";
        return Object{{"tag_name",tag},{"draft",draft},{"prerelease",beta},{"assets",Array{asset,zip}}};
    };
    Array feed{release("v0.10.0"),release("v0.9.9"),release("v1.1.0"),release("v2.0.0",false,true)};
    require(Engine::launcherUpdate(feed,"0.9.5","beta",false)["tag"]=="v0.10.0","Beta ordering");
    feed.append(release("v1.0.0",false));
    auto portable=Engine::launcherUpdate(feed,"0.9.5","beta",true);
    require(portable["tag"]=="v1.0.0" && portable["name"]=="DML-Portable.zip","Portable graduation");
    require(Engine::launcherUpdate(feed,"1.0.0","stable",false).isEmpty() &&
        Engine::launcherUpdate(feed,"0.9.5","development",false).isEmpty(),"Unexpected testing update");
    feed.append(release("v1.0.1",false));
    require(Engine::launcherUpdate(feed,"1.0.0","stable",false)["name"]=="DML-Setup.exe","Stable update");
    logLine("Update channels, version ordering and package selection passed");
}
static void tests(Engine &e,QString root) {
    e.path=root;
    mkdir(root+"/NuclearOption_Data");write(root+"/NuclearOption.exe","test");
    Store s(root);
    require(!s.ready() && s.inventory().isEmpty(),"Clean state");
    require(e.diagnose(s)["issues"].toArray().first().toObject()["kind"]=="loader","Missing loader");
    e.loader(s);
    require(s.ready() && s.inventory().isEmpty(),"Loader installation");
    s.create("Single");
    s.activate("Single");
    e.run("install","NO-GPD");
    require(s.contents("Single").size()==2,"Single install and CNO dependency");
    bool refused=false;
    try {e.run("toggle","CNO-EVIL");} catch(const QString &) {refused=true;}
    require(refused,"Dependency guard");
    refused=false;
    try {s.importFile("Bad.zip",sampleZip("../outside.dll"));} catch(const QString &) {refused=true;}
    require(refused,"ZIP traversal");
    s.importFile("Example.zip",sampleZip("BepInEx/plugins/Example/NO-GPD.dll"));
    refused=false;
    try {s.toggle("Example",true);} catch(const QString &) {refused=true;}
    require(refused,"Duplicate plugin");
    require(QDir(s.library+"/.mods").removeRecursively(),"Clear temporary import fixture");
    s.activate("My original setup");s.remove("Single");
    auto singleKey=s.packs(true).first().toObject()["key"].toString();
    e.loadPack({});
    require(e.preview.size()==9,"Preview");
    int verified=0;
    auto oldProgress=e.progress;
    e.progress=[&](QString phase,QString file,qint64 received,qint64 total,int index,int count){
        if(phase=="verified") {
            require(!file.isEmpty() && received==total && total>0 && index==verified+1 && count==9,"Pack progress");
            ++verified;
        }
    };
    e.run("pack","dunlun");
    e.progress=oldProgress;
    require(verified==9,"Missing verified files");
    logLine("Progress: 9/9 pack files verified");
    require(s.contents("dunlun").size()==9 && s.contents(s.active).isEmpty(),"Pack isolation");
    s.activate("dunlun");
    require(e.diagnose(s)["issues"].toArray().isEmpty(),"Clean preset diagnostics");
    for(auto row:e.rows(s)) {
        Object m=row.toObject();
        if(!m["included"].toBool()) continue;
        logLine(m["name"].toString()+" "+m["installed"].toString());
        require(m["status"]=="ok","Installed version: "+m["name"].toString());
    }
    e.run("export","dunlun",root+"/shared.json");e.loadPack(root+"/shared.json");
    require(e.preview.size()==9,"Sharing");
    s.create("Копия",s.active);
    s.toggle("NO-GPD",false);
    require(s.contents("Копия").size()==9 && s.contents(s.active).size()==8,"Isolation");
    require(s.copies()["NO-GPD"].size()==2,"Connected packs");
    bool blocked=false;
    try {e.run("removeMod","CNO-EVIL","Копия");} catch(const QString &){blocked=true;}
    require(blocked,"Delete dependency guard");
    s.create("Removal","Копия");
    write(s.library+"/Removal/patchers/NO-GPD/test.txt","test");
    e.run("removeMod","NO-GPD","Removal");
    require(s.contents("Removal").size()==8 && s.contents("Копия").size()==9 &&
        !QFileInfo::exists(s.library+"/Removal/patchers/NO-GPD") &&
        !QFileInfo::exists(root+"/NO-ModInstaller-backups"),"Permanent scoped delete");
    s.remove("Removal");
    s.importFile("DeleteMe.dll","test");
    s.toggle("DeleteMe",true);s.toggle("DeleteMe",false);
    e.run("removeMod","DeleteMe",s.active);
    require(!s.inventory().contains("deleteme") && !QFileInfo::exists(root+"/NO-ModInstaller-backups"),"Parked import removal");
    logLine("Linked packs, dependency guard, permanent deletion without backups, patchers and parked imports passed");
    s.toggle("NO-GPD",true);
    s.rename("Копия","Copy");s.remove("Copy");
    for(auto entry:s.packs(true)) {
        auto key=entry.toObject()["key"].toString();
        if(key!=singleKey && key.endsWith("_Copy")) s.restore(key,"Training");
    }
    s.activate("Training");s.importFile("Personal.dll","test");
    s.toggle("Personal",true);s.toggle("Personal",false);
    s.activate("dunlun");
    const auto gpdFile=s.live+"/plugins/NO-GPD/NO-GPD.dll";
    const auto originalGpd=read(gpdFile);
    e.loadVersions(s,"NO-GPD",false);
    require(e.versions.size()>=4 && e.versions.first().toObject()["asset"].toString().contains("Aryx"),"Offline release history");
    auto latestGpd=fileVersion(gpdFile);
    e.run("version","NO-GPD","0.9.1");
    require(fileVersion(gpdFile)=="0.9.1" && read(s.library+"/Training/plugins/NO-GPD/NO-GPD.dll")==originalGpd,"Scoped version change");
    {
        Engine receiver;receiver.path=root;
        auto shared=e.sharePack(s,s.active);
        auto code=shared["exact"].toString();
        receiver.loadCode(s,code,false,false);
        require(receiver.preview.size()==9 && receiver.pinned.size()==9 &&
                receiver.pinned["NO-GPD"]["version"]=="0.9.1","Pinned preview");
        receiver.run("pack","Импорт");
        require(s.active=="dunlun" && read(s.library+"/Импорт/plugins/NO-GPD/NO-GPD.dll")==read(gpdFile),
                "Pinned pack byte comparison");
        auto russian=e.sharePack(s,"Импорт");
        receiver.loadCode(s,russian["current"].toString(),false,false);
        require(receiver.previewName=="Импорт" && receiver.pinned.isEmpty() && receiver.preview.size()==9,"Unicode inactive pack");
        receiver.loadCode(s,code,true,false);
        require(receiver.pinned.isEmpty(),"Override shared versions");
        receiver.loadCode(s,code,false,false);
        receiver.loadPack({});
        require(receiver.pinned.isEmpty(),"JSON reset pinned versions");
        auto damaged=code;damaged[8]=damaged[8]=='a'?'b':'a';
        auto encoded=[](QByteArray data) {
            auto check=QCryptographicHash::hash(data,QCryptographicHash::Sha256).left(4);
            return "DML1-"+QString::fromLatin1((data+check).toBase64(QByteArray::Base64UrlEncoding|QByteArray::OmitTrailingEquals));
        };
        for(auto bad:QStringList{damaged,code.chopped(3),"https://example.org/mod.zip",QString(2048,'A'),
                                 encoded("../bad|B"),encoded("test|X"),encoded("test|A1.1.4"),encoded("test|B99.99.99"),
                                 encoded("test|B|B"),encoded("test|Bhttps://example.org/file")}) {
            bool rejected=false;
            try {receiver.loadCode(s,bad,false,false);} catch(const QString &){rejected=true;}
            require(rejected,"Invalid code accepted");
        }
        receiver.loadCode(s,encoded("test|A"),false,false);
        require(receiver.preview.contains("Blueprinter"),"Automatic dependencies");
        s.remove("Импорт");
        s.toggle("Personal",true);
        auto withLocal=e.sharePack(s,s.active);
        require(withLocal["excluded"]==1 && withLocal["exact"]==code,"Private imports excluded");
        s.toggle("Personal",false);
        logLine("Pinned and current codes, inactive pack, Unicode, import privacy and malformed codes passed");
    }
    Engine restarted;restarted.path=root;
    auto downgraded=read(gpdFile);
    write(gpdFile,downgraded+"changed");
    bool changed=false;
    try {restarted.run("rollback","NO-GPD",latestGpd);} catch(const QString &){changed=true;}
    require(changed && read(gpdFile)==downgraded+"changed","External change guard");
    write(gpdFile,downgraded);
    auto metadata=QJsonDocument::fromJson(read(s.library+"/"+s.active+"/.versions/NO-GPD.json")).object();
    auto backupFile=root+"/NO-ModInstaller-backups/"+metadata["backup"].toString()+"/BepInEx/plugins/NO-GPD/NO-GPD.dll.bak";
    write(backupFile,"changed");
    bool corrupt=false;
    try {restarted.run("rollback","NO-GPD",latestGpd);} catch(const QString &error){corrupt=error.contains("checksum");}
    require(corrupt && read(gpdFile)==downgraded,"Backup checksum guard");
    write(backupFile,originalGpd);
    restarted.run("rollback","NO-GPD",latestGpd);
    require(read(gpdFile)==originalGpd,"Offline restore after restart");
    restarted.run("rollback","NO-GPD","0.9.1");
    restarted.run("install","NO-GPD");
    require(read(gpdFile)==originalGpd,"Return to catalog version");
    bool guarded=false;
    e.loadVersions(s,"Blueprinter",false);
    try {e.run("version","Blueprinter","2.2.1");} catch(const QString &error){guarded=error.contains("Aryx");}
    require(guarded,"Version dependency guard");
    s.toggle("Aryx Weapons Pack",false);
    const auto bp=s.live+"/plugins/Blueprinter_2.2.";
    auto currentBp=read(bp+"2.dll");
    e.run("version","Blueprinter","2.2.1");
    require(!QFileInfo::exists(bp+"2.dll") && QFileInfo::exists(bp+"1.dll"),"Versioned DLL replacement");
    e.run("rollback","Blueprinter","2.2.2");
    require(read(bp+"2.dll")==currentBp && !QFileInfo::exists(bp+"1.dll"),"Versioned DLL restore");
    s.toggle("Aryx Weapons Pack",true);
    auto extension=s.live+"/plugins/CNO-Extensions/";
    auto oldDll=read(extension+"CnoExtensions.dll"),font=read(extension+"ChakraPetch-SemiBold.ttf");
    auto oldTag=fileVersion(extension+"CnoExtensions.dll");
    e.loadVersions(s,"CNO-Extensions",false);
    e.run("version","CNO-Extensions",oldTag=="0.4.6"?"0.4.4":"0.4.6");
    e.run("rollback","CNO-Extensions",oldTag);
    require(read(extension+"CnoExtensions.dll")==oldDll && read(extension+"ChakraPetch-SemiBold.ttf")==font,"Multi-file restore");
    logLine("Damaged backup rejected; versioned DLL and multi-file rollback passed");
    e.loadVersions(s,"NO-GPD",false);
    logLine("Verified NO-GPD downgrade, pack isolation, external changes, offline restore and dependency protection");
    write(s.live+"/config/check","before");
    mkdir(s.live+"/config/z");
    try {e.install(s,{{"BepInEx/config/check","after"},{"BepInEx/config/z","fail"}});}
    catch(const QString &) {}
    require(text(s.live+"/config/check")=="before","Rollback");
    auto active=s.active;
    auto previous=s.library+"/"+active+"/plugins";
    write(s.library+"/switch.txt",(active+"\r\nTraining").toUtf8());
    move(s.live+"/plugins",previous);
    move(s.library+"/Training/plugins",s.live+"/plugins");
    Store recovered(root);
    require(recovered.active==active && !QFile::exists(s.library+"/switch.txt") && !QFile::exists(previous),"Switch recovery");
    if(qEnvironmentVariableIsSet("NO_QT_TRANSFER_TEST")) {
        auto original=qgetenv("LOCALAPPDATA");
        auto restore=qScopeGuard([&]{qputenv("LOCALAPPDATA",original);});
        qputenv("LOCALAPPDATA",root.toLocal8Bit());
        Engine fresh;
        int samples=0;bool complete=false;
        fresh.progress=[&](QString phase,QString,qint64 bytes,qint64 total,int,int){
            if(phase=="download" && bytes>0 && bytes<total) ++samples;
            if(phase=="verified" && bytes>0) complete=true;
        };
        fresh.download("https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.0/DNL-Setup.exe",
                       "232341a78f21fede088d4c6fd10d1069f70f3d75b25bbf81b4778fa286aaa0ad");
        require(complete && samples>0,"Live download progress");
        logLine("Live installer download: "+QString::number(samples)+" intermediate progress updates, SHA-256 verified");
    }
    if(qEnvironmentVariableIsSet("NO_QT_LIVE")) {
        Engine live=e;
        live.run("github","croezus/CNO-EVIL");
        require(!live.assets.isEmpty(),"Live release");
        live.refresh();
        int notes=0;
        for(auto mod:live.catalog) if(!mod["notes"].toString().isEmpty()) ++notes;
        logLine("Live release notes: "+QString::number(notes));
        auto url=live.catalog["CNO-EVIL"]["url"].toString();
        require(url.endsWith(".zip") && !url.contains("NOMM"),"Standard CNO ZIP");
        logLine("Live GitHub: "+url+" "+live.warning);
        live.checkLauncher();
    }
    logLine("Loader, preset, profile switches, imports, restore, sharing and rollback passed.");
}

class Controller: public QObject {
    Q_OBJECT
    Q_PROPERTY(QVariantMap data READ data NOTIFY changed)
    Q_PROPERTY(QString path READ path NOTIFY changed)
    Q_PROPERTY(bool busy READ busy NOTIFY busyChanged)
    Engine engine;
    Object snapshot;
    bool running=false;
    QSettings prefs=AppPaths::settings();
public:
    QSettings &settings() { return prefs; }
    bool test=false;
    void start(QString root,bool smoke) {
        test=!root.isEmpty();
        if(test) {
            offlineTests(root);
            if(smoke) return;
            tests(engine,root);Store s(root);snapshot=engine.state(s);
        }
        else {
            engine.path=prefs.value("QtFolder").toString();
            if(!QFile::exists(engine.path+"/NuclearOption.exe")) engine.path=detect();
        }
    }
    QVariantMap data() const {return snapshot.toVariantMap();}
    QString path() const {return engine.path;}
    bool busy() const {return running;}
    Q_INVOKABLE bool first() {return !test && prefs.value("QuickGuideSeen").toInt()!=1;}
    Q_INVOKABLE int viewMode() {return test?0:qBound(0,prefs.value("PluginView",0).toInt(),1);}
    Q_INVOKABLE void saveView(int mode) {if(!test) prefs.setValue("PluginView",qBound(0,mode,1));}
    Q_INVOKABLE QString colorScheme() {return test?"default":prefs.value("ColorScheme","default").toString();}
    Q_INVOKABLE void saveColorScheme(QString scheme) {if(!test) prefs.setValue("ColorScheme",scheme);}
    Q_INVOKABLE QString iconImage(QString base,QString accent,QString text,bool light) {
        if(!QColor::isValidColorName(base) || !QColor::isValidColorName(accent) || !QColor::isValidColorName(text)) return {};
        QFile file(":/jet-icon.svg");
        if(!file.open(QIODevice::ReadOnly)) return {};
        QColor background(light?text:base);
        QColor highlight(light?base:accent);
        auto mix=[&](int amount) {
            auto channel=[&](int a,int b){return (a*(100-amount)+b*amount+50)/100;};
            return QColor(channel(background.red(),highlight.red()),channel(background.green(),highlight.green()),
                          channel(background.blue(),highlight.blue())).name();
        };
        auto svg=file.readAll();
        const QList<QByteArray> originals{"#0B1C29","#5BEACC","#EDFFFA","#218C87","#102A39"};
        const QList<QString> colors{background.name(),highlight.name(),light?base:text,mix(54),mix(13)};
        for(int i=0;i<originals.size();++i)
            svg.replace(originals[i],QByteArray("@role")+QByteArray::number(i));
        for(int i=0;i<colors.size();++i)
            svg.replace(QByteArray("@role")+QByteArray::number(i),QColor(colors[i]).name().toLatin1());
        return "data:image/svg+xml;base64,"+QString::fromLatin1(svg.toBase64());
    }
    Q_INVOKABLE QString jetImage(QString base,QString button,QString border,QString text,QString accent) {
        QFile file(":/jet.svg");
        if(!file.open(QIODevice::ReadOnly)) return {};
        auto svg=file.readAll();
        const QList<QString> colors{base,button,border,text,accent};
        const QList<QByteArray> originals{"#242933","#3B4252","#4C566A","#ECEFF4","#88C0D0"};
        for(int i=0;i<colors.size();++i) {
            if(!QColor::isValidColorName(colors[i])) return {};
            svg.replace(originals[i],QByteArray("@role")+QByteArray::number(i));
        }
        for(int i=0;i<colors.size();++i)
            svg.replace(QByteArray("@role")+QByteArray::number(i),QColor(colors[i]).name().toLatin1());
        return "data:image/svg+xml;base64,"+QString::fromLatin1(svg.toBase64());
    }
    Q_INVOKABLE void guideSeen() {
        if(!test) prefs.setValue("QuickGuideSeen",1);
    }
    Q_INVOKABLE QString local(QUrl url) {return url.toLocalFile();}
    Q_INVOKABLE bool sameVersion(QString a,QString b) {
        return !a.isEmpty() && QVersionNumber::fromString(a).normalized()==QVersionNumber::fromString(b).normalized();
    }
    Q_INVOKABLE void checkInBackground() {
        if(test || QString(Build::channel)=="development") return;
        auto watcher=new QFutureWatcher<QString>(this);
        connect(watcher,&QFutureWatcher<QString>::finished,this,[this,watcher]{
            auto tag=watcher->result();watcher->deleteLater();
            if(!tag.isEmpty()) emit available(tag);
        });
        watcher->setFuture(QtConcurrent::run([]{
            try {Engine e;e.checkLauncher();return e.update["tag"].toString();}
            catch(const QString &) {return QString();}
        }));
    }
    Q_INVOKABLE void run(QString op,QString arg,QString value) {
        if(running) return;
        if(op=="folder") {engine.path=arg;snapshot={};op="scan";}
        running=true;emit progress("","",0,-1,1,1);emit busyChanged();
        struct Result {Engine e;Object state;QString error;};
        auto watcher=new QFutureWatcher<Result>(this);
        connect(watcher,&QFutureWatcher<Result>::finished,this,[this,watcher,op]{
            auto r=watcher->result();watcher->deleteLater();
            engine=r.e;snapshot=r.state;running=false;
            if(!test && snapshot["valid"].toBool()) prefs.setValue("QtFolder",engine.path);
            emit busyChanged();
            emit changed();
            if(!engine.installer.isEmpty()) {
                if(QProcess::startDetached(engine.installer,{})) QCoreApplication::quit();
                else r.error="Could not start installer.";
                engine.installer.clear();
            }
            emit finished(op,r.error);
        });
        watcher->setFuture(QtConcurrent::run([this,e=engine,op,arg,value]() mutable {
            Object state;QString error;
            e.progress=[this](QString phase,QString file,qint64 received,qint64 total,int index,int count){
                emit progress(phase,file,received,total,index,count);
            };
            try {e.run(op,arg,value);} catch(const QString &msg){error=msg;}
            try {Store s(e.path);state=e.state(s);} catch(const QString &msg){
                if(op=="check" || op=="upgrade") state["update"]=e.update;
                else error=msg;
            }
            return Result{e,state,error};
        }));
    }
signals:
    void busyChanged();
    void progress(QString phase,QString file,qint64 received,qint64 total,int index,int count);
    void available(QString tag);
    void changed();
    void finished(QString op,QString error);
};
int main(int argc,char **argv) {
    QGuiApplication app(argc,argv);
    app.setApplicationDisplayName("DML — DunluN's Mod Launcher");
    app.setApplicationVersion(Build::display);
    const bool smoke=app.arguments().contains("--smoke-test");
    bool test=smoke || app.arguments().contains("--test");
    if(AppPaths::portable()) {
        QTemporaryFile probe(AppPaths::data()+"/write-XXXXXX");
        if(!QDir().mkpath(AppPaths::data()) || !probe.open()) {
            if(!test) MessageBoxW(nullptr,L"Extract DML to a writable folder before running it.",L"DML",MB_OK);
            return 30;
        }
        qputenv("QML_DISK_CACHE_PATH",QFile::encodeName(AppPaths::cache()+"/qml"));
    }
    if(test) {
        QDir().mkpath(QDir::tempPath()+"/opencode");
        QFile::remove(logFile());
        qInstallMessageHandler([](QtMsgType,const QMessageLogContext &,const QString &m){logLine(m);});
    }
    HANDLE mutex=CreateMutexW(nullptr,TRUE,test?nullptr:L"Local\\dunlun.NO-ModInstaller");
    if(!mutex || (!test && GetLastError()==ERROR_ALREADY_EXISTS)) {
        MessageBoxW(nullptr,L"DML is already open.",L"DML",MB_OK);return 1;
    }
    QTemporaryDir tmp;
    QQuickStyle::setStyle("Basic");
    app.setWindowIcon(QIcon(":/launcher.ico"));
    Controller bridge;
    try {
        if(test) {
            require(tmp.isValid(),"Test directory");
            app.setProperty("isolatedTestRoot",tmp.path());
        }
        if(smoke) {
            require(AppPaths::portable()==app.arguments().contains("--portable"),"Wrong distribution mode");
            if(AppPaths::portable()) {
                require(bridge.settings().format()==QSettings::IniFormat &&
                        AppPaths::cache()==app.applicationDirPath()+"/data/cache","Wrong portable storage");
                if(app.arguments().contains("--relocated"))
                    require(bridge.settings().value("SmokeTest")=="persisted","Lost portable settings");
                else {
                    bridge.settings().setValue("SmokeTest","persisted");
                    bridge.settings().sync();
                    require(bridge.settings().status()==QSettings::NoError,"Could not save portable settings");
                }
            }
        }
        bridge.start(test?tmp.path():QString(),smoke);
    } catch(QString message) {logLine(message);return 2;}
    WindowDecoration decoration(bridge.settings(),test);
    Languages languages(test?nullptr:&bridge.settings());
    QQmlApplicationEngine ui;
    QObject::connect(&languages,&Languages::changed,&ui,&QQmlEngine::retranslate);
    ui.rootContext()->setContextProperty("i18n",&languages);
    ui.rootContext()->setContextProperty("decoration",&decoration);
    ui.rootContext()->setContextProperty("backend",&bridge);
    ui.rootContext()->setContextProperty("testing",test);
    ui.rootContext()->setContextProperty("portableMode",AppPaths::portable());
    ui.rootContext()->setContextProperty("updatesEnabled",QString(Build::channel)!="development");
    ui.load(QUrl("qrc:/Main.qml"));
    if(ui.rootObjects().isEmpty()) return 3;
    auto window=qobject_cast<QQuickWindow*>(ui.rootObjects().first());
    decoration.initialize(window);
    window->show();
    if(smoke) {
        QTimer::singleShot(250,&app,[&]{
            languages.select("ru");
            app.exit(languages.code()=="ru" && window->isVisible()?0:31);
        });
        return app.exec();
    }
    if(test && app.arguments().contains("--decoration-test")) {
        const QStringList themes{"gruvbox","nord","rose-pine","solarized-light","github-light"};
        const auto directory=QDir::tempPath()+"/opencode/decoration/";
        QDir().mkpath(directory);
        auto timer=new QTimer(window);
        QObject::connect(timer,&QTimer::timeout,window,[window,&decoration,themes,directory,index=0]() mutable {
            const int count=themes.size();
            if(index) {
                const int step=index-1;
                const bool integrated=step>=2*count;
                const bool maximized=(step/count)%2;
                const auto name=themes[step%count]+(integrated?"-integrated":"-native")
                                +(maximized?"-maximized":"-restored");
                auto header=window->findChild<QQuickItem*>("window-header");
                if(header && integrated) {
                    const HWND h=reinterpret_cast<HWND>(window->winId());
                    if((GetWindowLongPtrW(h,GWL_STYLE)&WS_CAPTION)!=WS_CAPTION) {
                        logLine("Missing native caption style: "+name);QCoreApplication::exit(25);return;
                    }
                    for(auto *item:header->childItems()) {
                        if(!item->isVisible() || item->width()<=0) continue;
                        const auto center=item->mapToScene(item->boundingRect().center())*window->devicePixelRatio();
                        POINT p{qRound(center.x()),qRound(center.y())};
                        ClientToScreen(h,&p);
                        const auto hit=SendMessageW(h,WM_NCHITTEST,0,MAKELPARAM(p.x,p.y));
                        if(hit!=(item->objectName()=="window-heading"?HTCAPTION:HTCLIENT)) {
                            logLine("Header hit test failed: "+name);QCoreApplication::exit(25);return;
                        }
                    }
                }
                const auto image=window->grabWindow();
                const auto sidebar=window->property("sidebarColor").value<QColor>();
                if(image.isNull() || image.pixelColor(0,0)!=sidebar ||
                   image.pixelColor(image.width()/2,0)!=window->color()) {
                    logLine("Top edge backgrounds failed: "+name);QCoreApplication::exit(25);return;
                }
                if(integrated && !image.isNull()) {
                    const int x=image.width()-qRound(decoration.topInset()*image.devicePixelRatio());
                    const int y=qRound(decoration.topInset()*image.devicePixelRatio()/2);
                    if(!image.valid(x,y) || image.pixelColor(x,y)!=window->color()) {
                        logLine("Caption background mismatch: "+name);QCoreApplication::exit(25);return;
                    }
                }
                if(!header || (integrated && header->mapToScene({0,0}).y()<decoration.topInset()+12)
                   || integrated!=(decoration.topInset()>0)
                   || (window->windowState()==Qt::WindowMaximized)!=maximized
                   || !image.save(directory+name+".png")) {
                    logLine("Decoration check failed: "+name);QCoreApplication::exit(25);return;
                }
                logLine(name+" inset="+QString::number(decoration.topInset()));
            }
            if(index==4*count || (index==2*count && !decoration.supported())) {
                logLine(decoration.supported()?"Both decoration modes passed":"Native fallback passed; integration unavailable");
                QCoreApplication::quit();return;
            }
            if(index%count==0) {
                if((index/count)%2) window->showMaximized();
                else window->showNormal();
                decoration.setIntegrated(index>=2*count);
            }
            window->setProperty("schemeId",themes[index%count]);
            ++index;
        });
        timer->start(450);
    } else if(test && qEnvironmentVariableIsSet("NO_QT_FRAMES")) {
        QTimer::singleShot(500,[window]{
            auto flight=window->findChild<QQuickItem*>("flight");
            auto dir=QDir::tempPath()+"/opencode/ifrit/";
            if(!flight || !QDir().mkpath(dir)){QCoreApplication::exit(10);return;}
            for(int i=0;i<280;i++) {
                flight->setProperty("route",i/70);
                flight->setProperty("phase",(i%70)/70.0);
                auto frame=window->grabWindow();
                auto scale=frame.devicePixelRatio();
                auto crop=QRectF(flight->mapToScene(QPointF())*scale,flight->size()*scale).toRect();
                if(!frame.copy(crop).save(dir+QString::number(i)+".png")){QCoreApplication::exit(11);return;}
            }
            QCoreApplication::quit();
        });
    } else if(test) {
        // Start each delay after the previous step finishes. On software-rendered
        // desktops a blocking screenshot can otherwise exhaust the next delay.
        auto step=[window,previous=static_cast<QTimer*>(nullptr)](int delay,auto action) mutable {
            auto timer=new QTimer(window);
            timer->setSingleShot(true);
            timer->setTimerType(Qt::PreciseTimer);
            timer->setInterval(delay);
            QObject::connect(timer,&QTimer::timeout,window,action);
            if(previous) QObject::connect(previous,&QTimer::timeout,timer,[timer]{timer->start();});
            else timer->start();
            previous=timer;
        };
        bridge.run("scan","","");
        step(800,[window,&bridge]{
            if(bridge.busy() || !bridge.data()["ready"].toBool()) {logLine("Async scan failed");QCoreApplication::exit(4);return;}
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt.png");
            auto expr=new QQmlExpression(qmlContext(window),window,"grid.itemAtIndex(0).children[0]",window);
            QPointer<QObject> before=expr->evaluate().value<QObject*>();
            auto flip=[window]{
                QQmlExpression toggle(qmlContext(window),window,"send('toggle','Input Device Lock'); !overlay.visible && toggling");
                return toggle.evaluate().toBool();
            };
            if(!before || !flip()){logLine("Toggle overlay failed");QCoreApplication::exit(12);return;}
            QTimer::singleShot(350,[window,expr,before,flip,&bridge]{
                if(bridge.busy() || !before || before!=expr->evaluate().value<QObject*>() || !flip()){
                    logLine("Toggle delegate retention failed");QCoreApplication::exit(13);return;
                }
                logLine("Toggle retained plugin cards without overlay");
            });
        });
        step(750,[window,&bridge]{
            if(bridge.busy() || window->property("failed").toBool()){logLine("Toggle failed: "+(bridge.busy()?QString("busy"):window->property("note").toString()));QCoreApplication::exit(14);return;}
            window->setProperty("page","preview");
        });
        step(430,[window,&languages]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-preview.png");
            window->resize(860,590);languages.select("ru");window->setProperty("page","packs");
        });
        step(470,[window,&bridge,&languages]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-ru.png");
            QQmlExpression settingsCheck(qmlContext(window),window,
                "settings.open(); settings.visible && languageChoice.currentValue==='ru' && languageChoice.accessibleLabel==='Язык'");
            if(!settingsCheck.evaluate().toBool()){
                logLine("Settings check failed: "+settingsCheck.error().toString());QCoreApplication::exit(16);return;
            }
            auto lightIcon=bridge.iconImage("#FFFFFF","#0969DA","#1F2328",true).section(',',1).toLatin1();
            auto iconSvg=QByteArray::fromBase64(lightIcon);
            if(!iconSvg.contains("fill=\"#1f2328\"") || !iconSvg.contains("fill=\"#ffffff\"")) {
                logLine("Light icon colors failed");QCoreApplication::exit(17);return;
            }
            QQmlExpression defaultIcon(qmlContext(window),window,"brandingIcon.source.toString()");
            auto defaultSvg=QByteArray::fromBase64(defaultIcon.evaluate().toString().section(',',1).toLatin1());
            if(!defaultSvg.contains("fill=\"#62edcf\"") || !defaultSvg.contains("fill=\"#f3fcff\"")
                || !defaultSvg.contains("fill=\"#0b111b\"")) {
                logLine("Default icon colors failed");QCoreApplication::exit(17);return;
            }
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-settings.png");
            QQmlExpression themeCheck(qmlContext(window),window,
                "schemeId='github-light'; schemes.length===15 && schemeChoice.currentIndex===10"
                " && workspaceColor.toString().toLowerCase()==='#eff2f5' && mint.toString().toLowerCase()==='#0969da'"
                " && bannerShade.radius===activeBanner.radius"
                " && activeBanner.gradient.stops[0].color.toString()!==activeBanner.gradient.stops[1].color.toString()"
                " && bannerShade.gradient.stops[0].color.a>0"
                " && brandingIcon.source.toString().startsWith('data:image/svg+xml;base64,')");
            if(!themeCheck.evaluate().toBool()){
                logLine("Color scheme check failed: "+themeCheck.error().toString());QCoreApplication::exit(17);return;
            }
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-settings-light.png");
            QQmlExpression overflow(qmlContext(window),window,
                "const fits = !settingsBar.visible && settingsScroll.contentHeight <= settingsScroll.height;"
                "schemeId='solarized-dark'; settings.problem='Long scan error\\n'.repeat(32); fits");
            if(!overflow.evaluate().toBool()){
                logLine("Unexpected settings overflow: "+overflow.error().toString());QCoreApplication::exit(16);return;
            }
            window->resize(840,560);
        });
        step(250,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-settings-overflow.png");
            QQmlExpression scroll(qmlContext(window),window,
                "settingsScroll.contentY=settingsScroll.contentHeight-settingsScroll.height;"
                "settingsBar.visible && settingsScroll.contentY>0 && settings.height<=win.height"
                " && settingsClose.mapToItem(win.contentItem,0,settingsClose.height).y<=win.height");
            if(!scroll.evaluate().toBool()){
                logLine("Settings overflow check failed: "+scroll.error().toString());QCoreApplication::exit(16);return;
            }
        });
        step(200,[window,&bridge,&languages]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-settings-scrolled.png");
            QQmlExpression resetTheme(qmlContext(window),window,"settings.problem=''; schemeId='default'");
            resetTheme.evaluate();
            window->resize(860,590);
            QQmlExpression closeSettings(qmlContext(window),window,"settings.close()");
            closeSettings.evaluate();
            languages.select("en");
            window->setProperty("page","home");
            window->setProperty("previewTransfer",true);
            emit bridge.progress("download","AryxWeaponsPack_1.1.4.dll",15852340,26100736,4,9);
        });
        step(550,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/no-qt-progress.png");
            window->setProperty("previewTransfer",false);
            window->setProperty("viewMode",1);
        });
        step(500,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-list.png");
            window->resize(2250,760);
        });
        step(250,[window]{
            auto flight=window->findChild<QQuickItem*>("flight");
            auto jet=window->findChild<QQuickItem*>("ifrit");
            auto art=window->findChild<QObject*>("jet-art");
            if(!flight || !jet || !art || flight->width()<window->width()-320) {logLine("Flight width failed");QCoreApplication::exit(5);return;}
            QQmlExpression ready(qmlContext(art),art,"status===Image.Ready");
            if(!ready.evaluate().toBool()) {logLine("Jet artwork failed: "+ready.error().toString());QCoreApplication::exit(5);return;}
            for(int route=0;route<4;route++) {
                flight->setProperty("route",route);
                flight->setProperty("phase",0.0);
                auto start=jet->position();
                flight->setProperty("phase",0.5);
                auto mid=jet->position();
                flight->setProperty("phase",1.0);
                auto end=jet->position();
                if(qMin(start.x(),end.x())+jet->width()>1 || qMax(start.x(),end.x())<flight->width()
                    || (start.x()>end.x())!=bool(route%2) || QLineF(mid,(start+end)/2).length()>0.1
                    || (qAbs(start.y()-end.y())>1)!=(route>=2)) {
                    logLine("Flight route failed");QCoreApplication::exit(5);return;
                }
            }
            flight->setProperty("route",0);
            flight->setProperty("phase",0.1);
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-wide.png");
            logLine("Full-width Ifrit path passed: "+QString::number(flight->width()));
            window->resize(860,590);
            flight->setProperty("animate",true);
        });
        step(300,[window]{
            auto jet=window->findChild<QObject*>("ifrit");
            auto flight=window->findChild<QObject*>("flight");
            if(!jet || !flight || flight->property("phase").toReal()<=0 || flight->property("phase").toReal()>=0.5) {
                logLine("Flight did not restart");QCoreApplication::exit(6);return;
            }
            auto x=jet->property("x").toReal();
            QTimer::singleShot(430,[window,jet,x]{
                if(jet->property("x").toReal()<=x){logLine("Flight stalled");QCoreApplication::exit(7);return;}
                logLine("Ifrit animation advanced");
                QVariant fixture=QVariantMap{{"name","NO-GPD"},{"packs",QStringList{"Training","dunlun"}}};
                if(!QMetaObject::invokeMethod(window,"deleteMod",Q_ARG(QVariant,fixture))) QCoreApplication::exit(8);
            });
        });
        step(850,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-delete.png");
            QQmlExpression fixture(qmlContext(window),window,
                "prompt.close();viewMode=0;db=Object.assign({},db,{mods:[{name:'Very long plugin name with a VeryLongUnbrokenPluginIdentifierThatMustRemainVisible123456789',version:'1.2.3',packs:['Training'],on:true}].concat(db.mods)})");
            fixture.evaluate();
            if(fixture.hasError()){logLine(fixture.error().toString());QCoreApplication::exit(9);return;}
            window->resize(1020,760);
        });
        step(600,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-wrap.png");
            QQmlExpression check(qmlContext(window),window,
                "browse(db.catalog,'dunlun',0,4).length>=4 && browse(db.catalog,'croezus',0,0)[0].name==='CNO-EVIL'"
                " && browse(db.catalog,'',2,0).length>=9 && browse(db.catalog,'xyz-nothing',0,0).length===0"
                " && sortedMods([{version:'1.2'},{version:'1.10'}],3)[0].version==='1.10'"
                " && !!localDrop(['file:///C:/Test%20Folder/Mod.ZIP']) && !localDrop(['file:///C:/bad.exe'])"
                " && !localDrop(['https://example.com/mod.dll']) && !localDrop(['file:///C:/a.dll','file:///C:/b.dll'])");
            if(!check.evaluate().toBool()){logLine("Browser checks failed: "+check.error().toString());QCoreApplication::exit(15);return;}
            window->setProperty("page","catalog");window->resize(1150,760);
        });
        step(500,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-browser.png");
            QQmlExpression open(qmlContext(window),window,"inspectMod(db.catalog.find(m=>m.name==='NO-GPD'))");
            open.evaluate();
            if(open.hasError()){logLine(open.error().toString());QCoreApplication::exit(16);}
        });
        step(460,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-details.png");
            QQmlExpression close(qmlContext(window),window,"detailsPanel.close();i18n.select('ru')");
            close.evaluate();window->resize(840,560);
        });
        step(490,[window,&bridge,&tmp]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-browser-ru.png");
            QQmlExpression translated(qmlContext(window),window,
                "db.catalog.some(m=>description(m) && description(m)!==m.description"
                " && browse([m],description(m),0,0).length===1)");
            if(!translated.evaluate().toBool()){
                logLine("Catalog translation failed: "+translated.error().toString());QCoreApplication::exit(16);return;
            }
            logLine("Browser search, installed filter, numeric sorting, details and drop validation passed");
            try {
                Store s(tmp.path());
                Engine e;
                require(e.diagnose(s)["log"].toObject()["status"]=="missing","Missing log");
                s.create("Training example");s.activate("Training example");
                const auto plugins=s.live+"/plugins/";
                write(plugins+"Legacy/Blueprinter_2.1.dll","test");
                write(plugins+"Blueprinter_2.2.2.dll","test");
                write(plugins+"Example/NO-GPD.dll","test");
                auto file=s.live+"/LogOutput.log";
                QByteArray log="[Fatal  : Old] ignored\n"+QByteArray(1048576,'x')+"\n[Error  : Example] missing plugin\n";
                for(int i=0;i<101;++i) log+="[Warning: Example] test\n";
                write(file,log);
                auto tail=e.diagnose(s)["log"].toObject();
                require(tail["partial"].toBool() && tail["errors"]==1 && tail["warnings"]==101 &&
                    tail["events"].toArray().size()==101,"Bounded log scan");
                write(file,"[Info   : BepInEx] Loading\n[Warning: Example] Duplicate plugin detected\n"
                           "[Error  : Example] Dependency missing: CNO-EVIL\nSystem.InvalidOperationException: Example failure\n");
                auto report=e.diagnose(s);
                auto findings=report["issues"].toArray();
                require(report["count"]==3 && findings.size()==2 && findings[0].toObject()["kind"]=="duplicate" &&
                    findings[1].toObject()["detail"]=="CNO-EVIL" && report["log"].toObject()["errors"]==2 &&
                    report["log"].toObject()["warnings"]==1 && read(plugins+"Example/NO-GPD.dll")=="test","Diagnostics results");
                logLine("Duplicate DLL, missing dependency, clean pack, missing log and bounded log checks passed");
            } catch(const QString &error) {logLine(error);QCoreApplication::exit(17);return;}
            QQmlExpression run(qmlContext(window),window,"db=Qt.binding(function(){return backend.data});send('diagnostics')");
            run.evaluate();
            if(run.hasError()){logLine(run.error().toString());QCoreApplication::exit(18);}
        });
        step(950,[window,&languages]{
            if(window->property("page")!="diagnostics"){logLine("Diagnostics page failed");QCoreApplication::exit(19);return;}
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-diagnostics-ru.png");
            languages.select("en");
            window->resize(1150,760);
        });
        step(450,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-diagnostics.png");
            window->setProperty("diagnosticTab",1);
        });
        step(400,[window,&bridge]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-errors.png");
            bridge.run("switch","dunlun","");
        });
        step(670,[window]{
            QQmlExpression open(qmlContext(window),window,"if(db.active==='dunlun' && db.versions.length>=4){page='home';picker.open()}else throw Error('missing versions')");
            open.evaluate();
            if(open.hasError()){logLine(open.error().toString());QCoreApplication::exit(20);}
        });
        step(470,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-versions.png");
            QQmlExpression share(qmlContext(window),window,"picker.close();go('packs');exporting='dunlun';send('share',exporting)");
            share.evaluate();
            if(share.hasError()){logLine(share.error().toString());QCoreApplication::exit(21);}
        });
        step(610,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-share.png");
            QQmlExpression receive(qmlContext(window),window,"if(!shareBox.visible || !shareBox.code)throw Error('Missing code');shareBox.close();i18n.select('ru');codeField.text=shareBox.code;receive.open()");
            receive.evaluate();window->resize(840,560);
            if(receive.hasError()){logLine(receive.error().toString());QCoreApplication::exit(22);}
        });
        step(500,[window]{
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-import-ru.png");
            QQmlExpression preview(qmlContext(window),window,"previewCode.click()");
            preview.evaluate();
            if(preview.hasError()){logLine(preview.error().toString());QCoreApplication::exit(23);}
        });
        step(700,[window]{
            if(window->property("page")!="preview" || window->property("packName")!="dunlun 2"){
                logLine("Preview name collision failed");QCoreApplication::exit(24);return;
            }
            window->grabWindow().save(QDir::tempPath()+"/opencode/dml-shared-preview.png");
            logLine("PASS");QCoreApplication::quit();
        });
    }
    return app.exec();
}
#include "main.moc"
