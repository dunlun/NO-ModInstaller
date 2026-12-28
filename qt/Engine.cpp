#include "Engine.h"
#include "AppPaths.h"
#include "BuildVersion.h"
#include <QtNetwork>
#include <QtConcurrent>
using namespace fs;
static const QString graphics="Frame Generation",aryx="Aryx Weapons Pack",gpd="NO-GPD";
static const QMap<QString,QString> targets={
    {"CNO-EVIL","CNO-EVIL/CNOEVIL.dll"},{"CNO-Extensions","CNO-Extensions/CnoExtensions.dll"},
    {gpd,"NO-GPD/NO-GPD.dll"},{"NO-HOTAS","NO-HOTAS/NoHotas.dll"},
    {"Input Device Lock","InputDeviceLock.dll"},{"Loadout Camera","LoadoutCamera.dll"},
    {"NOControllerVibration","Pauel3312.NOControllerVibration.dll"},
    {graphics,"NuclearOptionDLSS/NuclearOptionDLSS.dll"}};
static QString str(const Object &o,QString k) {return o.value(k).toString();}
static QStringList strings(QJsonValue v) {return v.toVariant().toStringList();}
static bool matches(QString s,QString rule) {return QRegularExpression(QRegularExpression::anchoredPattern(rule)).match(s).hasMatch();}
static bool newer(QString a,QString b) {
    return QVersionNumber::fromString(a).normalized()>QVersionNumber::fromString(b).normalized();
}
static QByteArray get(QString url,int limit,std::function<void(qint64,qint64)> report={}) {
    QNetworkAccessManager net;
    QNetworkRequest req{QUrl(url)};
    req.setRawHeader("User-Agent",QByteArray("DML/")+Build::version);
    req.setTransferTimeout(limit<=4194304?6000:20000);
    auto reply=net.get(req);
    if(report) QObject::connect(reply,&QNetworkReply::downloadProgress,reply,report);
    reply->setReadBufferSize(1024*1024);
    QEventLoop loop;
    QByteArray data;
    QObject::connect(reply,&QNetworkReply::readyRead,&loop,[&]{
        data+=reply->readAll();
        if(data.size()>limit) reply->abort();
    });
    QObject::connect(reply,&QNetworkReply::finished,&loop,&QEventLoop::quit);
    if(!reply->isFinished()) loop.exec();
    data+=reply->readAll();
    require(data.size()<=limit && !reply->error() && reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt()==200,
            url+" — "+reply->errorString());
    return data;
}
static Object latest(QString repo) {
    auto r=QJsonDocument::fromJson(get("https://api.github.com/repos/"+repo+"/releases/latest",4194304)).object();
    require(!r["draft"].toBool() && !r["prerelease"].toBool() && matches(str(r,"tag_name"),"[a-zA-Z0-9_+-][a-zA-Z0-9_.+-]{0,100}"),"Invalid release.");
    return r;
}
QByteArray Engine::download(QString url,QString digest,int index,int count) {
    require(matches(digest,"[a-f0-9]{64}") && url.startsWith("https://github.com/"),"Invalid release checksum.");
    auto file=AppPaths::cache()+"/"+digest+"."+url.section('.',-1);
    auto valid=[&](const QByteArray &b){return QCryptographicHash::hash(b,QCryptographicHash::Sha256).toHex()==digest.toLatin1();};
    auto name=url.section('/',-1);
    if(QFile::exists(file)) {
        progress("cache",name,0,-1,index,count);
        auto b=read(file);
        if(valid(b)) {
            progress("verified",name,b.size(),b.size(),index,count);
            return b;
        }
    }
    progress("download",name,0,-1,index,count);
    auto data=get(url,512*1024*1024,[&](qint64 received,qint64 total){
        progress("download",name,received,total,index,count);
    });
    progress("verify",name,data.size(),data.size(),index,count);
    require(valid(data),"SHA-256 mismatch: "+url);
    write(file,data);
    progress("verified",name,data.size(),data.size(),index,count);
    return data;
}
static Array releaseFiles(QString repo,Object release,QString suffix="dll|zip") {
    Array list;
    for(auto val:release["assets"].toArray()) {
        auto a=val.toObject();
        auto name=str(a,"name");
        if(!matches(name.toLower(),"[a-z0-9_-][a-z0-9_.+-]{0,180}\\.("+suffix+")") ||
           !matches(str(a,"digest"),"sha256:[a-f0-9]{64}") || a["size"].toInteger()<=0 || a["size"].toInteger()>512*1024*1024) continue;
        list.append(Object{{"name",name},{"url","https://github.com/"+repo+"/releases/download/"+str(release,"tag_name")+"/"+name},
                           {"sha256",str(a,"digest").mid(7)}});
    }
    return list;
}
Engine::Engine() {
    for(auto val:QJsonDocument::fromJson(read(":/catalog.json")).array()) {
        Object m=val.toObject();
        m["source"]=str(m,"url").section('/',0,4);
        catalog.insert(str(m,"name"),m);
    }
    require(!catalog.isEmpty() && catalog.contains(graphics) && catalog.contains(gpd),"Invalid embedded catalog.");
    for(auto m:catalog) for(auto dep:strings(m["requires"]))
        require(catalog.contains(dep) && catalog[dep]["requires"].toArray().isEmpty(),"Invalid catalog dependency.");
}
void Engine::refresh() {
    warning.clear();
    progress("check","GitHub",0,catalog.size(),1,1);
    try {
        auto feed=QJsonDocument::fromJson(get("https://raw.githubusercontent.com/dunlun/NO-ModInstaller/main/catalog.json",524288)).array();
        require(!feed.isEmpty(),"Invalid feed.");
        auto next=catalog;
        for(auto entry:feed) {
            auto remote=entry.toObject();
            auto name=str(remote,"name"),version=str(remote,"version");
            if(!catalog.contains(name)) continue; // New sources require a reviewed launcher build.
            require(matches(version,"\\d+(\\.\\d+){1,3}"),"Invalid feed item.");
            auto &local=next[name];
            if(!newer(version,str(local,"version"))) continue;
            for(QString key:QStringList{"url","aryxUrl"}) {
                if(!local.contains(key)) continue;
                QString digest=key=="url"?"sha256":"aryxSha256";
                auto url=str(remote,key);
                require(url.section('/',0,-3)==str(local,"source")+"/releases/download" &&
                    matches(url.section('/',-2,-2),"[a-zA-Z0-9_+-][a-zA-Z0-9_.+-]{0,100}") &&
                    url.section('/',-1)==str(local,key).section('/',-1).replace(str(local,"version"),version) &&
                    matches(str(remote,digest),"[a-f0-9]{64}"),"Invalid feed URL.");
                local[key]=url;local[digest]=remote[digest];
            }
            local["version"]=version;local.remove("notes");
        }
        catalog=next;
    } catch(const QString &) {warning="Using the embedded catalog.";}
    QThreadPool pool;pool.setMaxThreadCount(4);
    QMap<QString,QFuture<Object>> jobs;
    for(auto name:catalog.keys()) {
        auto owner=str(catalog[name],"source").mid(19);
        jobs[name]=QtConcurrent::run(&pool,[owner]{
            try {return latest(owner);} catch(const QString &) {return Object{};}
        });
    }
    int checked=0;
    for(auto &m:catalog) try {
        auto complete=qScopeGuard([&]{progress("check","GitHub",++checked,catalog.size(),1,1);});
        auto repo=str(m,"source").mid(19);
        auto r=jobs[str(m,"name")].result();
        require(!r.isEmpty(),"GitHub unavailable.");
        auto files=releaseFiles(repo,r);
        auto version=str(r,"tag_name").remove(QRegularExpression("^[vV]"));
        if(str(m,"name")=="Input Device Lock")
            for(auto a:files) if(str(a.toObject(),"name").startsWith("InputDeviceLock_"))
                version=str(a.toObject(),"name").mid(16).chopped(4);
        require(matches(version,"\\d+(\\.\\d+){1,3}"),"Invalid version.");
        if(str(m,"url").section('/',-2,-2)==str(r,"tag_name"))
            m["notes"]=str(r,"body").trimmed().left(12000);
        if(!newer(version,str(m,"version"))) continue;
        Object next=m;
        for(QString key:QStringList{"url","aryxUrl"}) {
            if(!m.contains(key)) continue;
            auto filename=str(m,key).section('/',-1).replace(str(m,"version"),version);
            Object found;
            for(auto a:files) if(str(a.toObject(),"name")==filename) found=a.toObject();
            require(!found.isEmpty(),"Missing release asset.");
            next[key]=found["url"];next[key=="url"?"sha256":"aryxSha256"]=found["sha256"];
        }
        next["version"]=version;
        next["notes"]=str(r,"body").trimmed().left(12000);
        m=next;
    } catch(const QString &) {warning="Some GitHub checks failed. Using saved versions.";}
}
static QString historyPath(const Store &s,QString name) {
    return "NO-ModInstaller-profiles/"+s.active+"/.versions/"+name+".json";
}
static QString hashBytes(const QByteArray &data) {
    return QString::fromLatin1(QCryptographicHash::hash(data,QCryptographicHash::Sha256).toHex());
}
static QStringList managedFiles(QString name,QString leaf) {
    QStringList paths;
    if(targets.contains(name) && name!=graphics) paths<<targets[name];
    else if((name==aryx || name=="Blueprinter") &&
            matches(leaf,"(?:AryxWeaponsPack|Blueprinter)_[0-9]+(?:\\.[0-9]+){1,3}\\.dll") && modName(leaf)==name)
        paths<<leaf;
    if(name=="CNO-Extensions") paths<<"CNO-Extensions/ChakraPetch-SemiBold.ttf"<<"CNO-Extensions/chakrapetch-OFL.txt";
    for(auto &path:paths) path.prepend("BepInEx/plugins/");
    return paths;
}
static Object previous(const Store &s,QString name) {
    auto file=s.game+"/"+historyPath(s,name);
    if(!QFileInfo(file).isFile()) return {};
    try {return QJsonDocument::fromJson(read(file,16384)).object();}
    catch(const QString &) {return {};}
}
Payload Engine::rollbackFiles(const Store &s,QString name) const {
    require(catalog.contains(name) && name!=graphics,"Unsupported plugin.");
    auto saved=previous(s,name);
    auto id=str(saved,"backup");
    auto before=managedFiles(name,str(saved,"before")),after=managedFiles(name,str(saved,"after"));
    require(matches(id,"[0-9a-f]{32}") && !before.isEmpty() && before.size()==after.size(),"No rollback available.");
    auto old=saved["old"].toObject(),current=saved["current"].toObject();
    Payload files;
    for(auto path:after)
        require(hashBytes(read(s.game+"/"+path))==str(current,path),"Installed files changed. Rollback cancelled.");
    for(auto path:before) {
        auto bytes=read(s.game+"/NO-ModInstaller-backups/"+id+"/"+path+".bak");
        require(hashBytes(bytes)==str(old,path),"Backup checksum mismatch.");
        files[path]=bytes;
    }
    return files;
}
void Engine::loadVersions(const Store &s,QString name,bool online) {
    require(catalog.contains(name) && name!=graphics,"Unsupported plugin.");
    auto m=catalog.value(name);
    auto source=str(m,"source").mid(19);
    auto releases=QJsonDocument::fromJson(read(":/versions.json")).object()[name].toArray();
    warning.clear();
    if(online) try {
        progress("check",source,0,-1,1,1);
        auto json=QJsonDocument::fromJson(get("https://api.github.com/repos/"+source+"/releases?per_page=30",4194304));
        require(json.isArray(),"Invalid release feed.");
        for(auto r:json.array()) releases.append(r);
    } catch(const QString &){warning="Some GitHub checks failed. Using saved versions.";}
    QMap<QVersionNumber,Object> candidates;
    candidates.insert(QVersionNumber::fromString(str(m,"version")),m);
    for(auto entry:releases) {
        auto r=entry.toObject();
        auto tag=str(r,"tag_name");
        if(r["draft"].toBool() || r["prerelease"].toBool() || !matches(tag,"[vV]?\\d+(\\.\\d+){1,3}")) continue;
        auto version=tag.remove(QRegularExpression("^[vV]"));
        auto files=releaseFiles(source,r);
        Object option=m;
        bool valid=true;
        for(QString key:QStringList{"url","aryxUrl"}) {
            if(!m.contains(key)) continue;
            auto expected=str(m,key).section('/',-1).replace(str(m,"version"),version);
            Object found;
            for(auto asset:files) if(str(asset.toObject(),"name")==expected) found=asset.toObject();
            if(found.isEmpty()) {valid=false;break;}
            option[key]=found["url"];
            option[key=="url"?"sha256":"aryxSha256"]=found["sha256"];
        }
        if(!valid) continue;
        option["version"]=version;
        auto number=QVersionNumber::fromString(version);
        if(!candidates.contains(number)) candidates.insert(number,option);
    }
    versionPack=s.active;versionMod=name;versions={};
    bool weapons=s.inventory().value(aryx.toCaseFolded()).on;
    for(auto it=candidates.cend();it!=candidates.cbegin();) {
        auto option=*(--it);
        option["asset"]=str(option,name==gpd && weapons?"aryxUrl":"url").section('/',-1);
        versions.append(option);
    }
}
Array Engine::rows(Store &s) const {
    Array result;
    auto items=s.inventory();
    for(Object m:catalog) {
        QString key=str(m,"name");
        m["author"]=str(m,"source").section('/',3,3);
        m["release"]=str(m,"source")+"/releases/tag/"+str(m,"url").section('/',-2,-2);
        auto mod=items.value(key.toCaseFolded());
        QString status="install",version;
        if(!mod.leaf.isEmpty()) {
            status="local";
            if(mod.on && mod.importId.isEmpty()) {
                QString relative=targets.value(key,mod.leaf);
                QString file=s.live+"/plugins/"+relative;
                if(!relative.section('/',0,0).compare(mod.leaf,Qt::CaseInsensitive) && QFileInfo(file).isFile()) {
                    version=fileVersion(file);
                    if(!version.isEmpty()) status=newer(str(m,"version"),version)?"update":"ok";
                }
            }
        }
        m["status"]=key==graphics?"setup":status;
        m["installed"]=version;
        if(!version.isEmpty() && key!=graphics) {
            auto saved=previous(s,key);
            if(str(saved,"after")==mod.leaf && str(saved,"installed")==version && str(saved,"version")!=version &&
               (key!=gpd || saved["aryx"].toBool()==items.value(aryx.toCaseFolded()).on))
                m["previous"]=saved["version"];
        }
        m["enabled"]=mod.on;
        m["included"]=preview.contains(key);
        m["asset"]=str(m,key==gpd && items.value(aryx.toCaseFolded()).on?"aryxUrl":"url").section('/',-1);
        auto planned=pinned.value(key,m);
        m["previewVersion"]=planned["version"];
        m["previewAsset"]=str(planned,key==gpd && preview.contains(aryx)?"aryxUrl":"url").section('/',-1);
        result.append(m);
    }
    return result;
}
Object Engine::state(Store &s) const {
    auto data=rows(s);
    auto locations=s.copies();
    Array mods;
    for(auto m:s.inventory()) {
        QString version;
        for(auto r:data) if(str(r.toObject(),"name")==m.name) version=str(r.toObject(),"installed");
        QStringList packs;
        for(auto copy:locations.value(m.name)) if(!packs.contains(copy.profile)) packs<<copy.profile;
        if(version.isEmpty()) {
            QString path=m.root+"/plugins/"+m.leaf;
            if(!m.importId.isEmpty() && !m.on) {
                path=s.library+"/"+s.active+"/"+m.leaf;
                if(!QFileInfo(path).isDir()) path=s.library+"/.mods/"+m.importId+"/files";
            }
            if(QFileInfo(path).isDir()) {
                safe(path);
                QString main=targets.value(m.name).section('/',-1);
                if(!main.isEmpty() && QFileInfo(path+"/"+main).isFile()) path+="/"+main;
                else {
                    QDirIterator it(path,{"*.dll"},QDir::Files,QDirIterator::Subdirectories);
                    QString single;
                    while(it.hasNext()) {
                        auto file=it.next();
                        if(single.isEmpty()) single=file;else single="-";
                        if(!QFileInfo(file).completeBaseName().compare(m.name,Qt::CaseInsensitive)) {single=file;break;}
                    }
                    path=single=="-"?QString():single;
                }
            }
            if(!path.isEmpty()) version=fileVersion(path);
        }
        mods.append(Object{{"name",m.name},{"on",m.on},{"version",version},{"packs",Array::fromStringList(packs)},{"leaf",m.leaf}});
    }
    return {{"valid",true},{"ready",s.ready()},{"active",s.active},{"packs",s.packs()},{"trash",s.packs(true)},
        {"mods",mods},{"catalog",data},{"assets",assets},{"repo",repo},{"preview",previewName},{"warning",warning},
        {"update",update},{"report",report},{"sort",s.sortMode()},{"sharing",sharing},{"pinned",!pinned.isEmpty()},
        {"versions",versionPack==s.active?versions:Array{}},{"versionMod",versionPack==s.active?versionMod:QString()}};
}
void Engine::loadPack(QString file) {
    auto p=QJsonDocument::fromJson(read(file.isEmpty()?":/dunlun.json":file,16384)).object();
    require(p["format"].toInt()==1 && !str(p,"name").trimmed().isEmpty() && str(p,"name").size()<=48 &&
            p["mods"].isArray() && p["mods"].toArray().size()<=catalog.size(),"Invalid modpack.");
    QStringList list;
    for(auto value:p["mods"].toArray()) {
        QString key=value.toString();
        require(catalog.contains(key),"Unsupported mod: "+key);
        if(key!=graphics) list<<key<<strings(catalog[key]["requires"]);
    }
    list.removeDuplicates();preview=list;previewName=str(p,"name");pinned.clear();
}

// DML1 identifiers are permanent. Append new entries without reordering old ones.
static const QStringList shareIds={aryx,"Blueprinter","CNO-EVIL","CNO-Extensions","Input Device Lock",
                                  "Loadout Camera",gpd,"NO-HOTAS","NOControllerVibration"};
static constexpr auto encoding=QByteArray::Base64UrlEncoding|QByteArray::OmitTrailingEquals;
static QString packCode(QByteArray data) {
    // Detect copy/paste mistakes. Only the launcher's catalog can supply download URLs.
    auto check=QCryptographicHash::hash(data,QCryptographicHash::Sha256).left(4);
    return "DML1-"+QString::fromLatin1((data+check).toBase64(encoding));
}
Object Engine::sharePack(const Store &s,QString name) const {
    auto display=name=="My original setup"?QString("default"):name;
    QByteArray current=display.toUtf8(),exact=current;
    QStringList included;
    int excluded=0;
    bool canPin=true;
    for(auto m:s.contents(name)) {
        int index=shareIds.indexOf(m.name);
        if(index<0 || !catalog.contains(m.name) || !m.importId.isEmpty()) {++excluded;continue;}
        require(!included.contains(m.name),"Resolve duplicate plugins before sharing.");
        included<<m.name;
        auto relative=targets.value(m.name,m.leaf);
        auto version=relative.section('/',0,0).compare(m.leaf,Qt::CaseInsensitive)==0?
            fileVersion(m.root+"/plugins/"+relative):QString();
        if(!matches(version,"\\d+(\\.\\d+){1,3}") || version.size()>31) canPin=false;
        auto token=QByteArray("|")+char('A'+index);
        current+=token;exact+=token+version.toLatin1();
    }
    for(auto key:included) for(auto dep:strings(catalog.value(key)["requires"]))
        if(!included.contains(dep)) canPin=false;
    return {{"name",display},{"mods",Array::fromStringList(included)},{"excluded",excluded},
            {"current",included.isEmpty()?QString():packCode(current)},
            {"exact",canPin && !included.isEmpty()?packCode(exact):QString()}};
}
void Engine::loadCode(const Store &s,QString code,bool useCurrent,bool online) {
    const QString invalid="Invalid or incomplete DML code.";
    code=code.trimmed();
    require(code.size()<=1024 && code.startsWith("DML1-"),invalid);
    auto bytes=QByteArray::fromBase64(code.mid(5).toLatin1(),encoding|QByteArray::AbortOnBase64DecodingErrors);
    require(bytes.size()>6 && packCode(bytes.chopped(4))==code,invalid);
    auto parts=bytes.chopped(4).split('|');
    auto name=QString::fromUtf8(parts.takeFirst());
    require(matches(name,"[\\p{L}\\p{N}_ -]{1,48}") && name.trimmed()==name && !parts.isEmpty(),invalid);
    QStringList mods;
    QMap<QString,QString> requested;
    for(auto token:parts) {
        require(!token.isEmpty() && token.size()<=32,invalid);
        auto key=shareIds.value(token[0]-'A');
        require(!key.isEmpty() && catalog.contains(key) && !mods.contains(key),invalid);
        mods<<key;
        if(token.size()>1) {
            auto version=QString::fromLatin1(token.mid(1));
            require(matches(version,"\\d+(\\.\\d+){1,3}"),invalid);
            requested[key]=version;
        }
    }
    require(requested.isEmpty() || requested.size()==mods.size(),invalid);
    for(auto key:QStringList(mods)) mods<<strings(catalog.value(key)["requires"]);
    mods.removeDuplicates();
    QMap<QString,Object> resolved;
    warning.clear();
    if(!useCurrent && !requested.isEmpty()) {
        require(mods.size()==requested.size(),invalid);
        auto lookup=*this;
        for(auto key:mods) {
            auto wanted=QVersionNumber::fromString(requested[key]).normalized();
            for(int attempt=0;attempt<(online?2:1);++attempt) {
                lookup.loadVersions(s,key,attempt==1);
                for(auto entry:lookup.versions) {
                    if(QVersionNumber::fromString(str(entry.toObject(),"version")).normalized()==wanted) {
                        resolved[key]=entry.toObject();break;
                    }
                }
                if(resolved.contains(key)) break;
            }
            require(resolved.contains(key),"Version unavailable: "+key+" "+requested[key]);
        }
    } else if(online) refresh();
    pinned=resolved;preview=mods;previewName=name;
}
Payload Engine::prepare(QStringList mods,bool weapons) {
    Payload files;
    int index=0;
    for(auto key:mods) {
        auto m=catalog.value(key);
        bool variant=key==gpd && weapons;
        auto url=str(m,variant?"aryxUrl":"url");
        auto bytes=download(url,str(m,variant?"aryxSha256":"sha256"),++index,mods.size());
        auto target=targets.value(key,url.section('/',-1));
        if(url.endsWith(".dll")) files["plugins/"+target]=bytes;
        else {
            auto content=unzip(bytes);
            QString src=key==gpd?"NO-GPD.dll":key=="Input Device Lock"?"InputDeviceLock/InputDeviceLock.dll":"BepInEx/plugins/"+target;
            require(content.contains(src),"Missing "+src);
            files["plugins/"+target]=content.value(src);
            if(key=="CNO-Extensions") for(QString leaf:QStringList{"ChakraPetch-SemiBold.ttf","chakrapetch-OFL.txt"}) {
                auto file="plugins/CNO-Extensions/"+leaf;
                require(content.contains("BepInEx/"+file),"Missing "+leaf);
                files[file]=content.value("BepInEx/"+file);
            }
        }
    }
    progress("install","",0,-1,1,1);
    return files;
}
void Engine::install(Store &s,Payload files) {
    s.closed();
    const auto backupId=id();
    QString backup=s.game+"/NO-ModInstaller-backups/"+backupId;
    QStringList remove,done;
    auto plugins=s.live+"/plugins";
    for(auto leaf:entries(plugins)) {
        if(leaf.startsWith("NO-Local-")) {
            QDirIterator it(plugins+"/"+leaf,{"*.dll"},QDir::Files,QDirIterator::Subdirectories);
            while(it.hasNext()) {
                auto local=pluginKey(QFileInfo(it.next()).fileName());
                for(auto file:files.keys()) require(pluginKey(file.section('/',-1))!=local,"Disable the imported copy first: "+local);
            }
        }
        if(!leaf.endsWith(".dll",Qt::CaseInsensitive)) continue;
        auto current="BepInEx/plugins/"+leaf;
        for(auto key:files.keys()) if(key.compare(current,Qt::CaseInsensitive) &&
            key.startsWith("BepInEx/plugins/") && pluginKey(key.section('/',-1))==pluginKey(leaf)) {
            require(modName(leaf)==aryx || modName(leaf)=="Blueprinter","Duplicate DLL: "+leaf);
            remove<<current;
        }
    }
    // Include the pack's rollback pointer in the same transaction as the plugin.
    QMap<QString,Object> records;
    const QString prefix="BepInEx/plugins/";
    for(auto file:files.keys()) {
        if(!file.startsWith(prefix) || !file.endsWith(".dll",Qt::CaseInsensitive)) continue;
        auto after=file.mid(prefix.size()).section('/',0,0);
        auto name=modName(after);
        if(!catalog.contains(name) || name==graphics) continue;
        auto next=managedFiles(name,after);
        if(next.isEmpty() || file!=next.first()) continue;
        QString before=after;
        int replacements=QFileInfo::exists(s.game+"/"+file)?1:0;
        for(auto path:remove) if(modName(path.section('/',-1))==name) {
            before=path.section('/',-1);++replacements;
        }
        require(replacements<=1,"Resolve duplicate plugins before updating "+name);
        auto prior=managedFiles(name,before);
        auto pointer=historyPath(s,name);
        if(QFileInfo::exists(s.game+"/"+pointer)) files[pointer]="{}";
        if(prior.isEmpty() || !QFileInfo::exists(s.game+"/"+prior.first())) continue;
        auto oldVersion=fileVersion(s.game+"/"+prior.first());
        if(oldVersion.isEmpty()) continue;
        Object old,current;
        for(auto path:prior) if(QFileInfo::exists(s.game+"/"+path)) old[path]=hashBytes(read(s.game+"/"+path));
        for(auto path:next) if(files.contains(path)) current[path]=hashBytes(files.value(path));
        if(old.size()!=prior.size() || current.size()!=next.size()) continue;
        records[pointer]={{"before",before},{"after",after},{"version",oldVersion},{"backup",backupId},
                          {"old",old},{"current",current},{"main",file}};
        if(name==gpd) records[pointer]["aryx"]=s.inventory().value(aryx.toCaseFolded()).on;
        files[pointer]="{}";
    }
    auto changes=files.keys()+remove;
    for(auto file:changes) {
        auto dest=s.game+"/"+file;safe(dest);
        if(QFileInfo(dest).isFile()) copy(dest,backup+"/"+file+".bak");
    }
    s.closed();
    try {
        for(auto file:changes) {
            if(records.contains(file)) continue;
            auto dest=s.game+"/"+file;
            if(remove.contains(file)) require(QFile::remove(dest),"Cannot remove "+dest);
            else write(dest,files.value(file));
            done.prepend(file);
        }
        for(auto pointer:records.keys()) {
            auto record=records.value(pointer);
            record["installed"]=fileVersion(s.game+"/"+str(record,"main"));
            write(s.game+"/"+pointer,QJsonDocument(record).toJson(QJsonDocument::Compact));
            done.prepend(pointer);
        }
    } catch(...) {
        bool ok=true;
        for(auto file:done) try {
            auto old=backup+"/"+file+".bak",dest=s.game+"/"+file;
            if(QFile::exists(old)) write(dest,read(old));else if(!QFile::remove(dest)) ok=false;
        } catch(...) {ok=false;}
        require(ok,"Incomplete rollback. Check "+backup);throw;
    }
}
void Engine::loader(Store &s) {
    for(auto leaf:QStringList{"winhttp.dll","doorstop_config.ini","BepInEx/core",".doorstop_version"})
        require(!QFileInfo::exists(s.game+"/"+leaf),"Check existing loader files: "+leaf);
    auto files=unzip(download("https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip",
        "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"));
    files.remove("changelog.txt");
    progress("install","BepInEx",0,-1,1,1);
    install(s,files);
}
void Engine::checkLauncher() {
    update={};
    if(QString(Build::channel)=="development") return;
    auto releases=QJsonDocument::fromJson(get("https://api.github.com/repos/dunlun/NO-ModInstaller/releases?per_page=30",4194304));
    require(releases.isArray(),"Invalid release feed.");
    update=launcherUpdate(releases.array(),Build::version,Build::channel,AppPaths::portable());
}
Object Engine::launcherUpdate(const Array &releases,QString current,QString channel,bool portable) {
    Object result;
    if(channel!="stable" && channel!="beta") return result;
    const QString asset=portable?"DML-Portable.zip":"DML-Setup.exe";
    for(auto entry:releases) {
        auto r=entry.toObject();
        auto tag=str(r,"tag_name");
        if(r["draft"].toBool(true) || !r["prerelease"].isBool() ||
           !matches(tag,"v\\d+\\.\\d+\\.\\d+") || !newer(tag.mid(1),current)) continue;
        const bool beta=tag.startsWith("v0.");
        if(beta!=r["prerelease"].toBool() || (beta && channel!="beta")) continue;
        for(auto a:releaseFiles("dunlun/NO-ModInstaller",r,"exe|zip")) if(str(a.toObject(),"name")==asset) {
            result=a.toObject();result["tag"]=tag;current=tag.mid(1);
        }
    }
    return result;
}
void Engine::run(QString op,QString arg,QString value) {
    if(op=="check") {progress("check","GitHub",0,-1,1,1);checkLauncher();return;}
    if(op=="upgrade" && !update.isEmpty() && !AppPaths::portable()) {
        auto file=QDir::tempPath()+"/NO-Qt-"+id()+".exe";
        auto bytes=download(str(update,"url"),str(update,"sha256"));
        progress("install","DML",0,-1,1,1);
        write(file,bytes);installer=file;return;
    }
    Store s(path);
    if(op=="diagnostics") {report=diagnose(s);return;}
    if(op!="catalog" && op!="updates" && op!="preview" && op!="github") report={};
    if(op=="scan") return;
    if(op=="removeMod") {
        QStringList dependents;
        for(auto key:catalog.keys()) if(strings(catalog[key]["requires"]).contains(arg)) dependents<<key;
        s.removeMod(arg,value,dependents);return;
    }
    if(op=="loader") {loader(s);return;}
    if(op=="new" || op=="clone") {s.create(arg,op=="clone"?value:"");return;}
    if(op=="switch") {s.activate(arg);return;}
    if(op=="rename") {s.rename(arg,value);return;}
    if(op=="delete") {s.remove(arg);return;}
    if(op=="restore") {s.restore(arg,value);return;}
    if(op=="order") {s.reorder(arg,value.toInt());return;}
    if(op=="sort") {s.sort(arg.toInt());return;}
    if(op=="preview") {loadPack(arg);refresh();return;}
    if(op=="share") {sharing=sharePack(s,arg);return;}
    if(op=="code") {loadCode(s,arg,value=="current");return;}
    if(op=="export") {
        auto pack=sharePack(s,arg);
        require(value.endsWith(".json",Qt::CaseInsensitive),"Choose a JSON file.");
        write(value,QJsonDocument(Object{{"format",1},{"name",pack["name"]},{"mods",pack["mods"]}}).toJson());return;
    }
    require(s.ready(),"Install BepInEx first.");
    if(op=="versions") {loadVersions(s,arg);return;}
    if(op=="catalog" || op=="updates") {refresh();return;}
    if(op=="pack") {
        require(!previewName.isEmpty(),"Preview the pack first.");
        s.closed();s.checkNewName(arg);
        auto request=*this;
        for(auto key:pinned.keys()) request.catalog[key]=pinned.value(key);
        s.create(arg,{},request.prepare(preview,preview.contains(aryx)));return;
    }
    if(op=="local") {s.importFile(QFileInfo(arg).fileName(),read(arg));return;}
    if(op=="github") {
        arg.remove(QRegularExpression("^https://github\\.com/")).remove(QRegularExpression("/$"));
        require(matches(arg,"[a-zA-Z0-9_-]+/[a-zA-Z0-9_-][a-zA-Z0-9_.-]*"),"Enter owner/repository.");
        progress("check",arg,0,-1,1,1);
        auto files=releaseFiles(arg,latest(arg));
        require(!files.isEmpty(),"No verified DLL or ZIP assets.");repo=arg;assets=files;return;
    }
    if(op=="asset") {
        auto a=assets.at(arg.toInt()).toObject();
        auto bytes=download(str(a,"url"),str(a,"sha256"));
        progress("install",str(a,"name"),0,-1,1,1);
        s.importFile(str(a,"name"),bytes);return;
    }
    auto items=s.inventory();
    auto on=[&](QString k){return items.value(k.toCaseFolded()).on;};
    if(op=="toggle") {
        bool enable=!on(arg);
        if(!enable) for(auto key:catalog.keys())
            require(!on(key) || !strings(catalog[key]["requires"]).contains(arg),"Disable "+key+" first.");
        QStringList done;
        try {
            if(enable) for(auto dep:strings(catalog.value(arg)["requires"])) if(!on(dep)) {
                require(items.contains(dep.toCaseFolded()),"Install "+dep+" first.");
                s.toggle(dep,true);done<<dep;
            }
            s.toggle(arg,enable);
        } catch(...) {for(auto dep:done) s.toggle(dep,false);throw;}
        return;
    }
    if(op=="graphics") {
        s.closed();
        require(!path.contains(QRegularExpression("[%\"!\\r\\n]")),"Unsupported game path.");
        auto m=catalog[graphics];
        auto files=unzip(download(str(m,"url"),str(m,"sha256")));
        progress("install",graphics,0,-1,1,1);
        QTemporaryDir tmp;
        require(tmp.isValid() && files.contains("Setup.cmd"),"Invalid graphics archive.");
        unpack(tmp.path(),files);s.closed();
        QProcess p;p.setWorkingDirectory(tmp.path());
        p.setProgram(qEnvironmentVariable("SystemRoot")+"/System32/cmd.exe");
        p.setNativeArguments("/d /v:off /c Setup.cmd "+QString(arg=="DLSS"?"DLSS":"FSR")+" \""+QDir::toNativeSeparators(path)+"\"");
        p.start();require(p.waitForFinished(-1) && p.exitCode()==0,"Graphics setup failed.");return;
    }
    require(op=="install" || op=="version" || op=="rollback","Unknown action.");
    QMap<QString,QString> status;
    Object selected;
    for(auto row:rows(s)) {
        auto name=str(row.toObject(),"name");
        status[name]=str(row.toObject(),"status");
        if(name==arg) selected=row.toObject();
    }
    if(op=="rollback" || op=="version") {
        require(!selected.isEmpty() && status[arg]!="local" && arg!=graphics,"Cannot replace local files.");
        s.closed();
        const auto installed=str(selected,"installed");
        if(op=="rollback") {
            require(!value.isEmpty() && str(selected,"previous")==value,"No rollback available.");
        } else {
            require(arg==versionMod && s.active==versionPack,"Refresh the version list.");
            Object option;
            for(auto v:versions) if(str(v.toObject(),"version")==value) option=v.toObject();
            require(!option.isEmpty(),"Unknown version.");
            selected=option;
        }
        if(newer(installed,value)) for(auto m:catalog)
            require(!on(str(m,"name")) || !strings(m["requires"]).contains(arg),"Disable "+str(m,"name")+" first.");
        if(op=="rollback") {
            for(auto dep:strings(selected["requires"])) require(on(dep),"Enable "+dep+" first.");
            install(s,rollbackFiles(s,arg));return;
        }
    }
    QStringList plan;
    if(arg=="all") {for(auto k:status.keys()) if(status[k]=="update") plan<<k;}
    else {require(op=="version" || status[arg]=="install" || status[arg]=="update","Cannot replace local files.");plan<<arg;}
    for(auto key:QStringList(plan)) for(auto dep:strings(catalog[key]["requires"])) {
        require(status[dep]!="local","Enable a compatible "+dep+" first.");
        if(status[dep]!="ok") plan<<dep;
    }
    if(plan.contains(aryx) && !on(aryx) && status[gpd]=="ok") {
        for(auto row:rows(s)) if(str(row.toObject(),"name")==gpd && !newer(str(row.toObject(),"installed"),str(catalog[gpd],"version"))) plan<<gpd;
    }
    plan.removeDuplicates();
    auto request=*this;
    if(op=="version") request.catalog[arg]=selected;
    auto mods=request.prepare(plan,plan.contains(aryx)||on(aryx));
    Payload files;
    for(auto key:mods.keys()) files["BepInEx/"+key]=mods[key];
    install(s,files);
}
