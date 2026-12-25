#include "Engine.h"

using namespace fs;

namespace {
// Inspect files directly: inventory() deliberately collapses copies with the same name.
void collect(const QString &dir,const QString &prefix,QMap<QString,QStringList> &paths,int &count) {
    for(const auto &leaf:entries(dir)) {
        const auto file=dir+"/"+leaf;
        safe(file);
        if(QFileInfo(file).isDir()) collect(file,prefix+leaf+"/",paths,count);
        else if(leaf.endsWith(".dll",Qt::CaseInsensitive)) {
            paths[modName(leaf).toCaseFolded()]<<prefix+leaf;
            ++count;
        }
    }
}

Object readLog(const QString &path) {
    safe(path);
    QFileInfo info(path);
    if(!info.exists()) return {{"status","missing"}};
    QFile f(path);
    if(!info.isFile() || !f.open(QIODevice::ReadOnly)) return {{"status","unreadable"}};
    constexpr qint64 limit=1024*1024;
    const auto offset=qMax<qint64>(0,f.size()-limit);
    if(!f.seek(offset)) return {{"status","unreadable"}};
    auto bytes=f.read(limit);
    if(f.error()!=QFile::NoError) return {{"status","unreadable"}};
    if(offset) {
        int newline=bytes.indexOf('\n');
        bytes.remove(0,newline<0?bytes.size():newline+1);
    }
    static const QRegularExpression header(
        R"(^\[\s*(Fatal|Error|Warning)\s*:\s*([^\]]*)\]\s*(.*)$)",QRegularExpression::CaseInsensitiveOption);
    static const QRegularExpression exception(R"(^[\w.]+Exception\s*:)");
    const auto lines=QString::fromUtf8(bytes).split('\n');
    Array events;
    int errors=0,warnings=0;
    for(auto it=lines.crbegin();it!=lines.crend();++it) {
        auto line=it->trimmed().left(1600);
        if(line.isEmpty()) continue;
        const auto match=header.match(line);
        if(!match.hasMatch() && !exception.match(line).hasMatch()) continue;
        bool warning=match.captured(1).compare("Warning",Qt::CaseInsensitive)==0;
        if(warning) ++warnings;else ++errors;
        if((warning?warnings:errors)<=100) events.append(Object{
            {"kind",warning?"warning":"error"},{"name",match.captured(2).trimmed()},
            {"detail",match.hasMatch()?match.captured(3):line}});
    }
    return {{"status","ok"},{"time",info.lastModified().toString("yyyy-MM-dd HH:mm")},
            {"partial",offset>0},{"events",events},{"errors",errors},{"warnings",warnings}};
}
}

Object Engine::diagnose(const Store &s) const {
    QMap<QString,QStringList> paths;
    int count=0;
    collect(s.live+"/plugins","",paths,count);
    Array issues;
    if(!s.ready()) issues.append(Object{{"kind","loader"},{"name","BepInEx 5"},
        {"detail","winhttp.dll  /  BepInEx/core/BepInEx.dll"}});
    for(auto it=paths.cbegin();it!=paths.cend();++it) {
        if(it.value().size()<2) continue;
        issues.append(Object{{"kind","duplicate"},{"name",modName(it.value().first().section('/',-1))},
                             {"detail",it.value().join("\n")}});
    }
    for(auto it=catalog.cbegin();it!=catalog.cend();++it) {
        if(!paths.contains(it.key().toCaseFolded())) continue;
        for(auto requirement:it.value()["requires"].toArray()) {
            const auto dep=requirement.toString();
            if(!paths.contains(dep.toCaseFolded()))
                issues.append(Object{{"kind","dependency"},{"name",it.key()},{"detail",dep}});
        }
    }
    Object log;
    try {log=readLog(s.live+"/LogOutput.log");}
    catch(const QString &) {log={{"status","unreadable"}};}
    return {{"count",count},{"issues",issues},{"log",log}};
}
