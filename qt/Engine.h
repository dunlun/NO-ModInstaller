#pragma once
#include "Store.h"

struct Engine {
    using Progress=std::function<void(QString,QString,qint64,qint64,int,int)>;
    Progress progress=[](QString,QString,qint64,qint64,int,int){};
    QByteArray download(QString url,QString digest,int index=1,int count=1);
    QString path,warning,previewName,repo,installer;
    QStringList preview;
    fs::Object sharing;
    QMap<QString,fs::Object> pinned;
    fs::Object sharePack(const Store &s,QString name) const;
    void loadCode(const Store &s,QString code,bool useCurrent=false,bool online=true);
    QMap<QString,fs::Object> catalog;
    fs::Array assets;
    fs::Object update;
    fs::Object report;
    fs::Array versions;
    QString versionMod,versionPack;
    void loadVersions(const Store &s,QString name,bool online=true);
    fs::Payload rollbackFiles(const Store &s,QString name) const;
    fs::Object diagnose(const Store &s) const;
    Engine();
    void refresh();
    fs::Array rows(Store &s) const;
    fs::Object state(Store &s) const;
    void run(QString op,QString arg={},QString value={});
    void loadPack(QString path);
    fs::Payload prepare(QStringList mods,bool aryx);
    void install(Store &s,fs::Payload files);
    void loader(Store &s);
    void checkLauncher();
    static fs::Object launcherUpdate(const fs::Array &releases,QString current,QString channel,bool portable);
};
