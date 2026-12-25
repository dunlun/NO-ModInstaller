#include "Store.h"
#include <windows.h>
#include <tlhelp32.h>
#include "miniz.h"

namespace fs {
void fail(const QString &message) { throw message; }
void require(bool ok,const QString &message) { if(!ok) fail(message); }
void safe(QString path) {
    if(path.startsWith(":/")) return;
    path=QDir::toNativeSeparators(QFileInfo(path).absoluteFilePath());
    while(path.size()>3) {
        DWORD flags=GetFileAttributesW(reinterpret_cast<LPCWSTR>(path.utf16()));
        require(flags==INVALID_FILE_ATTRIBUTES || !(flags&FILE_ATTRIBUTE_REPARSE_POINT),"Linked path: "+path);
        int i=path.lastIndexOf('\\');
        if(i<=2) break;
        path.truncate(i);
    }
}
void mkdir(const QString &path) {
    safe(path);
    require(QDir().mkpath(path),"Cannot create "+path);
}
QByteArray read(const QString &path,qint64 limit) {
    safe(path);
    QFile f(path);
    require(f.open(QIODevice::ReadOnly) && f.size()<=limit,"Cannot read "+path);
    auto bytes=f.readAll();
    require(bytes.size()==f.size(),"Incomplete read: "+path);
    return bytes;
}
QString text(const QString &path) { return QString::fromUtf8(read(path,65536)).trimmed(); }
void write(const QString &path,const QByteArray &bytes) {
    safe(path);
    mkdir(QFileInfo(path).absolutePath());
    QSaveFile f(path);
    require(f.open(QIODevice::WriteOnly) && f.write(bytes)==bytes.size() && f.commit(),"Cannot save "+path);
}
void move(const QString &from,const QString &to) {
    safe(from);safe(to);
    mkdir(QFileInfo(to).absolutePath());
    require(!QFileInfo::exists(to) && QDir().rename(from,to),"Cannot move "+from+" → "+to);
}
QStringList entries(const QString &path) {
    safe(path);
    QDir dir(path);
    require(!dir.exists() || dir.isReadable(),"Unreadable directory: "+path);
    return dir.entryList(QDir::AllEntries|QDir::Hidden|QDir::System|QDir::NoDotAndDotDot,QDir::Name);
}
void copy(const QString &from,const QString &to) {
    safe(from);safe(to);
    if(QFileInfo(from).isDir()) {
        mkdir(to);
        for(auto leaf:entries(from)) copy(from+"/"+leaf,to+"/"+leaf);
    } else {
        mkdir(QFileInfo(to).absolutePath());
        require(QFile::copy(from,to),"Cannot copy "+from);
    }
}
QString id() {return QUuid::createUuid().toString(QUuid::Id128);}
static void checkGameClosed() {
    HANDLE h=CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS,0);
    require(h!=INVALID_HANDLE_VALUE,"Cannot check running processes.");
    auto cleanup=qScopeGuard([&]{CloseHandle(h);});
    PROCESSENTRY32W entry{};
    entry.dwSize=sizeof(entry);
    require(Process32FirstW(h,&entry),"Cannot check running processes.");
    do {
        require(QString::fromWCharArray(entry.szExeFile).compare("NuclearOption.exe",Qt::CaseInsensitive)!=0,
                "Close Nuclear Option first.");
    } while(Process32NextW(h,&entry));
}
QString pluginKey(QString leaf) {
    leaf=leaf.toLower();
    leaf.replace(QRegularExpression("^(aryxweaponspack|blueprinter)_[0-9.]+\\.dll$"),"\\1.dll");
    return leaf;
}
QString modName(QString leaf) {
    if(leaf.endsWith(".dll",Qt::CaseInsensitive)) leaf.chop(4);
    QString key=pluginKey(leaf+".dll").chopped(4);
    static const QMap<QString,QString> names={
        {"cnoevil","CNO-EVIL"},{"cno-evil","CNO-EVIL"},{"cnoextensions","CNO-Extensions"},
        {"cno-extensions","CNO-Extensions"},{"aryxweaponspack","Aryx Weapons Pack"},
        {"blueprinter","Blueprinter"},{"nuclearoptiondlss","Frame Generation"},{"nohotas","NO-HOTAS"},
        {"no-hotas","NO-HOTAS"},{"no-gpd","NO-GPD"},{"inputdevicelock","Input Device Lock"},
        {"loadoutcamera","Loadout Camera"},{"pauel3312.nocontrollervibration","NOControllerVibration"}};
    return names.value(key,leaf);
}
QString fileVersion(QString file) {
    if(!QFileInfo(file).isFile()) return {};
    safe(file);
    auto suffix=QRegularExpression("^(?:AryxWeaponsPack|Blueprinter)_([0-9.]+)\\.dll$",QRegularExpression::CaseInsensitiveOption)
        .match(QFileInfo(file).fileName());
    if(suffix.hasMatch()) return suffix.captured(1);
    file=QDir::toNativeSeparators(QFileInfo(file).absoluteFilePath());
    auto path=reinterpret_cast<LPCWSTR>(file.utf16());
    auto size=GetFileVersionInfoSizeW(path,nullptr);
    if(size && size<=1024*1024) {
        QByteArray data(size,0);
        VS_FIXEDFILEINFO *info=nullptr;UINT length=0;
        if(GetFileVersionInfoW(path,0,size,data.data()) &&
           VerQueryValueW(data.data(),L"\\",reinterpret_cast<void**>(&info),&length) &&
           length>=sizeof(*info) && (info->dwFileVersionMS || info->dwFileVersionLS)) {
            QString v=QString("%1.%2.%3").arg(HIWORD(info->dwFileVersionMS)).arg(LOWORD(info->dwFileVersionMS)).arg(HIWORD(info->dwFileVersionLS));
            if(LOWORD(info->dwFileVersionLS)) v+="."+QString::number(LOWORD(info->dwFileVersionLS));
            return v;
        }
    }
    // BepInPlugin metadata for plugins without a Windows version resource.
    if(QFileInfo(file).size()>16*1024*1024) return {};
    const auto b=read(file);
    for(int i=0;i+12<b.size();++i) {
        if(b[i]!=1 || b[i+1]!=0) continue;
        int p=i+2;
        for(int s=0;s<2 && p<b.size();++s) p+=1+uchar(b[p]);
        if(p>=b.size()) continue;
        int n=uchar(b[p++]);
        if(n<5 || n>24 || p+n+2>b.size() || b[p+n] || b[p+n+1]) continue;
        auto v=QString::fromLatin1(b.mid(p,n));
        if(QRegularExpression("^\\d+\\.\\d+\\.\\d+(?:\\.\\d+)?$").match(v).hasMatch()) return v;
    }
    return {};
}
Payload unzip(const QByteArray &data,bool pluginsOnly) {
    mz_zip_archive zip{};
    require(mz_zip_reader_init_mem(&zip,data.constData(),size_t(data.size()),0),"Invalid ZIP archive.");
    auto cleanup=qScopeGuard([&]{mz_zip_reader_end(&zip);});
    const unsigned count=mz_zip_reader_get_num_files(&zip);
    require(count<=2048,"Too many ZIP entries.");
    const QString prefix="BepInEx/plugins/";
    QStringList paths;
    bool wrapped=false,hasDll=false;
    for(unsigned i=0;i<count;i++) {
        mz_zip_archive_file_stat stat{};
        require(mz_zip_reader_file_stat(&zip,i,&stat) && mz_zip_reader_get_filename(&zip,i,nullptr,0)==strlen(stat.m_filename)+1,"Invalid ZIP filename.");
        auto path=QString::fromUtf8(stat.m_filename).replace('\\','/');
        paths<<path;
        if(path.startsWith(prefix,Qt::CaseInsensitive)) wrapped=true;
    }
    Payload result;
    QSet<QString> seen;
    quint64 remaining=512ULL*1024*1024;
    for(unsigned i=0;i<count;i++) {
        QString path=paths[i];
        if(path.endsWith('/')) continue;
        for(auto part:path.split('/')) {
            static const QRegularExpression bad(R"re([<>:"|?*\x00-\x1f]|^(CON|AUX|PRN|NUL|COM[0-9]|LPT[0-9])(\.|$))re",QRegularExpression::CaseInsensitiveOption);
            require(!part.isEmpty() && part==part.trimmed() && !part.endsWith('.') && !bad.match(part).hasMatch(),"Unsafe ZIP path: "+path);
        }
        if(pluginsOnly) {
            if(wrapped && !path.startsWith(prefix,Qt::CaseInsensitive)) continue;
            if(wrapped) path.remove(0,prefix.size());
            require(!path.startsWith("BepInEx/",Qt::CaseInsensitive) &&
                !QRegularExpression("\\.(cmd|exe|bat|ps1|lnk|vbs|msi|scr|com|hta)$",QRegularExpression::CaseInsensitiveOption).match(path).hasMatch(),
                "Choose a plugin-only archive.");
        }
        if(path.endsWith(".dll",Qt::CaseInsensitive)) hasDll=true;
        require(!seen.contains(path.toCaseFolded()),"Duplicate ZIP path: "+path);
        seen.insert(path.toCaseFolded());
        mz_zip_archive_file_stat stat{};
        require(mz_zip_reader_file_stat(&zip,i,&stat) && stat.m_uncomp_size<=remaining,"Archive too large.");
        remaining-=stat.m_uncomp_size;
        QByteArray bytes(qsizetype(stat.m_uncomp_size),Qt::Uninitialized);
        require(mz_zip_reader_extract_to_mem(&zip,i,bytes.data(),size_t(bytes.size()),0),"ZIP extraction failed: "+path);
        result.insert(path,bytes);
    }
    require(!pluginsOnly || hasDll,"No plugin DLL found in the ZIP.");
    return result;
}
void unpack(const QString &root,const Payload &data) {
    for(auto i=data.cbegin();i!=data.cend();++i) write(root+"/"+i.key(),i.value());
}
}

using namespace fs;
static const QStringList trees={"plugins","config","patchers","cache","Blueprinter_Cache"};
static QString validate(QString name) {
    static const QRegularExpression allowed("^[\\p{L}\\p{N}_ -]{1,48}\\z");
    static const QRegularExpression reserved("^(CON|PRN|NUL|AUX|COM[0-9]|LPT[0-9])$",QRegularExpression::CaseInsensitiveOption);
    require(name.trimmed()==name && allowed.match(name).hasMatch() && !reserved.match(name).hasMatch(),
            "Use 1–48 letters, numbers, spaces, underscores or hyphens.");
    return name;
}
QString Store::slot(const QString &name) const {
    QString path=library+"/"+validate(name);
    safe(path);return path;
}
Store::Store(QString root) {
    require(!root.isEmpty(),"Select your Nuclear Option folder.");
    game=QDir::fromNativeSeparators(QDir(root).absolutePath());
    require(QFileInfo(game+"/NuclearOption.exe").isFile() && QFileInfo(game+"/NuclearOption_Data").isDir(),
            "Select the folder containing NuclearOption.exe and NuclearOption_Data.");
    live=game+"/BepInEx";library=game+"/NO-ModInstaller-profiles";
    safe(live);safe(library);
    active=QFile::exists(library+"/active.txt")?validate(text(library+"/active.txt")):"My original setup";
    if(QFile::exists(library+"/switch.txt")) recover();
    if(QFile::exists(library+"/rename.txt")) finishRename();
}
void Store::closed() const {
    // Only the fresh QTemporaryDir created by the test runner can be isolated.
    if(game==QCoreApplication::instance()->property("isolatedTestRoot").toString()) return;
    fs::checkGameClosed();
}
bool Store::ready() const {
    return QFileInfo(game+"/winhttp.dll").isFile() && fileVersion(live+"/core/BepInEx.dll").startsWith("5.");
}
QStringList Store::names() const {
    QStringList list{active};
    for(auto n:entries(library)) if(!n.startsWith('.') && n.compare(active,Qt::CaseInsensitive) && QFileInfo(library+"/"+n).isDir()) {
        slot(n);list<<n;
    }
    return list;
}
QString Store::available(QString name,QString except) const {
    auto path=slot(name);
    if(!name.compare("default",Qt::CaseInsensitive) && except!="My original setup" && names().contains("My original setup"))
        fail("A modpack with that name already exists.");
    if(name.compare(except,Qt::CaseInsensitive))
        require(!QFileInfo::exists(path) && active.compare(name,Qt::CaseInsensitive),"A modpack with that name already exists.");
    return path;
}
int Store::sortMode() const {
    auto file=library+"/order.txt";
    return QFile::exists(file)?qBound(0,text(file).section('\n',0,0).trimmed().toInt(),2):0;
}
QStringList Store::manual() const {
    auto left=names();
    QStringList result;
    auto file=library+"/order.txt";
    if(QFile::exists(file)) for(auto name:text(file).split('\n').mid(1)) {
        name=name.trimmed();
        if(left.removeOne(name)) result<<name;
    }
    return result+left;
}
QStringList Store::ordered() const {
    auto list=manual();int mode=sortMode();
    if(mode) list.sort(Qt::CaseInsensitive);
    if(mode==2) std::reverse(list.begin(),list.end());
    return list;
}
void Store::saveOrder(int mode,QStringList order) {
    write(library+"/order.txt",(QString::number(mode)+"\r\n"+order.join("\r\n")).toUtf8());
}
void Store::sort(int mode) {saveOrder(qBound(0,mode,2),manual());}
void Store::reorder(QString name,int delta) {
    auto list=ordered();int i=list.indexOf(name);
    require(i>=0 && qAbs(delta)==1 && i+delta>=0 && i+delta<list.size(),"Invalid order.");
    list.move(i,i+delta);saveOrder(0,list);
}
void Store::create(QString name,QString source,const Payload &payload) {
    closed();auto dest=available(name);
    bool clone=!source.isEmpty();
    require(!clone || names().contains(source),"Unknown modpack.");
    QString origin=clone && source!=active?slot(source):live;
    mkdir(library);
    QTemporaryDir stage(library+"/.create-XXXXXX");
    require(stage.isValid(),"Cannot stage profile.");
    for(auto tree:trees) {
        auto path=origin+"/"+tree;
        if(clone && !tree.endsWith("cache",Qt::CaseInsensitive) && QFileInfo(path).isDir()) copy(path,stage.filePath(tree));
        else mkdir(stage.filePath(tree));
    }
    if(clone) for(auto leaf:entries(slot(source)))
        if(leaf==".disabled" || leaf.startsWith("NO-Local-") || leaf=="selection.txt")
            copy(slot(source)+"/"+leaf,stage.filePath(leaf));
    if(!QFile::exists(stage.filePath("selection.txt"))) write(stage.filePath("selection.txt"),"128");
    unpack(stage.path(),payload);
    closed();move(stage.path(),dest);stage.setAutoRemove(false);
}
void Store::recover() {
    closed();auto file=library+"/switch.txt";
    auto pair=text(file).replace("\r","").split('\n');
    require(pair.size()==2 && pair.contains(active),"Invalid switch journal.");
    auto from=slot(pair[0]),to=slot(pair[1]);
    if(active==pair[0]) for(auto tree:trees) {
        auto saved=from+"/"+tree,next=to+"/"+tree,current=live+"/"+tree;
        if(!QFileInfo(next).isDir()) move(current,next);
        if(QFileInfo(saved).isDir()) move(saved,current);
    }
    require(QFile::remove(file),"Cannot finish switch recovery.");
}
void Store::activate(QString name) {
    closed();if(name==active) return;
    require(names().contains(name),"Unknown modpack.");
    auto from=slot(active),to=slot(name);
    mkdir(from);mkdir(live);
    for(auto tree:trees) {
        safe(live+"/"+tree);safe(to+"/"+tree);
        require(!QFileInfo::exists(from+"/"+tree) && QFileInfo(to+"/"+tree).isDir(),"Unexpected profile layout: "+tree);
    }
    write(library+"/switch.txt",(active+"\r\n"+name).toUtf8());
    try {
        for(auto tree:trees) {
            auto path=live+"/"+tree;
            if(QFileInfo(path).isDir()) move(path,from+"/"+tree);
            else mkdir(from+"/"+tree);
            move(to+"/"+tree,path);
        }
        write(library+"/active.txt",name.toUtf8());active=name;
        require(QFile::remove(library+"/switch.txt"),"Cannot clear switch journal.");
    } catch(...) {recover();throw;}
}
void Store::finishRename() {
    closed();auto file=library+"/rename.txt";
    auto pair=text(file).replace("\r","").split('\n');
    require(pair.size()==2,"Invalid rename journal.");
    auto from=slot(pair[0]),to=slot(pair[1]),stage=library+"/.renaming";
    if(!QFileInfo::exists(stage) && QFileInfo::exists(from)) move(from,stage);
    if(QFileInfo::exists(stage)) move(stage,to);
    require(QFileInfo(to).isDir(),"Cannot recover renamed pack.");
    if(active==pair[0]) {write(library+"/active.txt",pair[1].toUtf8());active=pair[1];}
    require(QFile::remove(file),"Cannot clear rename journal.");
}
void Store::rename(QString name,QString next) {
    closed();require(names().contains(name),"Unknown modpack.");
    if(name==next) return;
    available(next,name);
    require(!QFileInfo::exists(library+"/.renaming"),"Unfinished rename.");
    auto list=manual();list.replaceInStrings(QRegularExpression("^"+QRegularExpression::escape(name)+"$"),next);
    if(name==active) mkdir(slot(name));
    write(library+"/rename.txt",(name+"\r\n"+next).toUtf8());
    finishRename();saveOrder(sortMode(),list);
}
void Store::remove(QString name) {
    closed();require(name!=active && names().contains(name),"Switch to another pack before deleting the active pack.");
    auto ticks=QDateTime::currentMSecsSinceEpoch()*10000LL+621355968000000000LL;
    move(slot(name),library+"/.trash/"+QString::number(ticks)+"_"+name);
}
void Store::restore(QString key,QString name) {
    closed();require(QRegularExpression("^\\d+_").match(key).hasMatch(),"Invalid deleted pack.");
    validate(key.section('_',1));move(library+"/.trash/"+key,available(name));
}
static QSet<QString> dlls(QString path) {
    safe(path);
    QSet<QString> out;
    if(QFileInfo(path).isDir()) {
        for(auto leaf:entries(path)) out.unite(dlls(path+"/"+leaf));
    } else if(path.endsWith(".dll",Qt::CaseInsensitive)) out.insert(pluginKey(QFileInfo(path).fileName()));
    return out;
}
QList<Mod> Store::scan(QString base,QString name,bool enabled) const {
    QList<Mod> list;
    for(auto leaf:entries(base+"/plugins")) {
        if(dlls(base+"/plugins/"+leaf).isEmpty()) continue;
        Mod m{modName(leaf),leaf,base,name,{},enabled};
        auto label=library+"/.mods/"+leaf.mid(9)+"/name.txt";
        if(QRegularExpression("^NO-Local-[a-fA-F0-9]{32}$").match(leaf).hasMatch() && QFile::exists(label)) {
            m.importId=leaf.mid(9);m.name=text(label);
        }
        list.append(m);
    }
    return list;
}
QList<Mod> Store::contents(QString name) const {
    require(names().contains(name),"Unknown pack.");
    return scan(name==active?live:slot(name),name,true);
}
Array Store::packs(bool deleted) const {
    Array out;
    for(auto key:deleted?entries(library+"/.trash"):ordered()) {
        if(deleted && !key.contains('_')) continue;
        QString name=deleted?key.section('_',1):key;
        QStringList mods;
        for(auto m:deleted?scan(library+"/.trash/"+key,name):contents(name)) mods<<m.name;
        out.append(Object{{"name",name},{"key",key},{"mods",mods.join(", ")}});
    }
    return out;
}
QMap<QString,Mod> Store::inventory() const {
    QMap<QString,Mod> out;
    auto add=[&](Mod m) {
        QString key=m.name.toCaseFolded();
        if(!out.contains(key)) out.insert(key,m);
    };
    for(auto name:names()) {
        for(auto m:scan(name==active?live:slot(name),name,name==active)) if(m.importId.isEmpty() || m.on) add(m);
        for(auto m:scan(slot(name)+"/.disabled",name)) add(m);
    }
    for(auto key:entries(library+"/.mods")) {
        if(!QRegularExpression("^[a-fA-F0-9]{32}$").match(key).hasMatch()) continue;
        auto name=text(library+"/.mods/"+key+"/name.txt");
        if(out.contains(name.toCaseFolded()) && out.value(name.toCaseFolded()).importId!=key) name+=" (import)";
        add({name,"NO-Local-"+key,{},active,key,false});
    }
    return out;
}
// Keep the physical locations separate from the single row shown in My mods.
QMap<QString,QList<Mod>> Store::copies() const {
    QMap<QString,QList<Mod>> result;
    auto key=[](const Mod &m){return m.importId.isEmpty()?"disk:"+m.name.toCaseFolded():"import:"+m.importId;};
    QMap<QString,QString> labels;
    for(auto m:inventory()) labels[key(m)]=m.name;
    for(auto name:names()) {
        auto base=slot(name);
        auto list=scan(name==active?live:base,name,true)+scan(base+"/.disabled",name);
        for(auto leaf:entries(base)) {
            if(!QRegularExpression("^NO-Local-[a-fA-F0-9]{32}$").match(leaf).hasMatch()) continue;
            auto import=leaf.mid(9);
            if(labels.contains("import:"+import)) list.append(Mod{{},leaf,base,name,import,false});
        }
        for(auto m:list) if(labels.contains(key(m))) {
            m.name=labels[key(m)];
            result[m.name].append(m);
        }
    }
    return result;
}
void Store::removeMod(QString name,QString profile,const QStringList &dependents) {
    closed();
    auto item=inventory().value(name.toCaseFolded());
    require(item.name==name && !item.leaf.isEmpty(),"Refresh your library.");
    auto locations=copies().value(name);
    QStringList paths;
    if(!profile.isEmpty()) {
        require(names().contains(profile),"Unknown modpack.");
        QList<Mod> matches;
        for(auto m:locations) if(m.profile==profile) matches<<m;
        require(matches.size()==1,"Refresh your library.");
        auto m=matches.first();
        if(m.on) for(auto other:contents(profile)) if(dependents.contains(other.name,Qt::CaseInsensitive))
            fail("Disable "+other.name+" first.");
        auto plugin=m.root+(m.importId.isEmpty() || m.on?"/plugins/":"/")+m.leaf;
        paths<<plugin;
        if(m.importId.isEmpty()) {
            auto stem=QFileInfo(plugin).isDir()?m.leaf:QFileInfo(m.leaf).completeBaseName();
            require(!stem.isEmpty() && !stem.endsWith('.') && stem==stem.trimmed(),"Invalid plugin name.");
            auto patch=m.root+"/patchers/"+stem;
            if(QFileInfo(patch).isDir()) paths<<patch;
        }
    } else require(locations.isEmpty() && !item.importId.isEmpty(),"Refresh your library.");
    if(!item.importId.isEmpty() && locations.size()<=1) {
        bool archived=false;
        for(auto folder:entries(library+"/.trash")) {
            auto base=library+"/.trash/"+folder;
            if(QFileInfo::exists(base+"/plugins/"+item.leaf) || QFileInfo::exists(base+"/"+item.leaf)) archived=true;
        }
        if(!archived) paths<<library+"/.mods/"+item.importId;
        else require(!paths.isEmpty(),"Restore the deleted pack first.");
    }
    for(const auto &path:paths) {
        require(QDir::cleanPath(path)==path && (path.startsWith(live+"/") || path.startsWith(library+"/")),
                "Invalid plugin location.");
        safe(path);
        require(QFileInfo::exists(path),"Refresh your library.");
        if(QFileInfo(path).isDir()) {
            QDirIterator it(path,QDir::AllEntries|QDir::Hidden|QDir::System|QDir::NoDotAndDotDot,QDirIterator::Subdirectories);
            while(it.hasNext()) safe(it.next());
        }
    }
    closed();
    for(const auto &path:paths)
        require(QFileInfo(path).isDir()?QDir(path).removeRecursively():QFile::remove(path),"Cannot delete "+path);
}
void Store::change(const Mod &m,bool enable) {
    closed();
    auto home=slot(active);
    mkdir(home);
    auto target=live+"/plugins/"+m.leaf;
    QTemporaryDir stage(home+"/.copy-XXXXXX");
    require(stage.isValid(),"Cannot stage plugin.");
    if(!m.importId.isEmpty()) {
        auto parked=home+"/"+m.leaf;
        if(!enable) {move(target,parked);return;}
        bool restore=QFileInfo(parked).isDir();
        auto source=restore?parked:library+"/.mods/"+m.importId+"/files";
        auto keys=dlls(source);
        require(!keys.isEmpty() && !keys.intersects(dlls(live+"/plugins")),"Missing or duplicate plugin DLL.");
        if(!restore) {copy(source,stage.filePath("files"));source=stage.filePath("files");}
        move(source,target);return;
    }
    QString from=m.root,to=enable?live:home+"/.disabled";
    QStringList units{"plugins/"+m.leaf};
    auto patch="patchers/"+(QFileInfo(from+"/"+units.first()).isDir()?m.leaf:QFileInfo(m.leaf).completeBaseName());
    if(QFileInfo(from+"/"+patch).isDir()) units<<patch;
    if(enable) {
        require(!dlls(from+"/"+units.first()).intersects(dlls(live+"/plugins")),"Duplicate plugin DLL.");
        if(m.profile!=active) {
            for(auto unit:units) copy(from+"/"+unit,stage.filePath(unit));
            from=stage.path();
        }
    }
    QStringList done;
    try {for(auto unit:units) {move(from+"/"+unit,to+"/"+unit);done.prepend(unit);}}
    catch(...) {for(auto unit:done) move(to+"/"+unit,from+"/"+unit);throw;}
}
void Store::toggle(QString name,bool enable) {
    auto items=inventory();
    auto m=items.value(name.toCaseFolded());
    require(!m.leaf.isEmpty() && m.on!=enable,"Refresh your library.");
    change(m,enable);
}
void Store::importFile(QString leaf,const QByteArray &data) {
    require(QRegularExpression(R"(^[^\\/:*?"<>|]+\.(dll|zip)$)").match(leaf.toLower()).hasMatch(),"Choose a DLL or ZIP.");
    QString name=QFileInfo(leaf).completeBaseName();
    require(!inventory().contains(name.toCaseFolded()),"Already imported. Use a distinct filename.");
    mkdir(library+"/.mods");
    QTemporaryDir stage(library+"/.mods/.import-XXXXXX");
    require(stage.isValid(),"Cannot stage import.");
    write(stage.filePath("name.txt"),name.toUtf8());
    if(leaf.endsWith(".zip",Qt::CaseInsensitive)) unpack(stage.filePath("files"),unzip(data,true));
    else write(stage.filePath("files/"+leaf),data);
    move(stage.path(),library+"/.mods/"+id());stage.setAutoRemove(false);
}
