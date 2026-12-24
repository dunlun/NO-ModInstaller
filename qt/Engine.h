#pragma once
#include "Store.h"

struct Engine {
    QString path,warning,previewName,repo,installer;
    QStringList preview;
    QMap<QString,fs::Object> catalog;
    fs::Array assets;
    fs::Object update;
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
};
