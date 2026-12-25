#pragma once
#include <QtCore>
#include <functional>

namespace fs {
using Object = QJsonObject;
using Array = QJsonArray;
[[noreturn]] void fail(const QString &message);
void require(bool ok, const QString &message);
void safe(QString path);
void mkdir(const QString &path);
QByteArray read(const QString &path, qint64 limit=512*1024*1024);
void write(const QString &path, const QByteArray &bytes);
void move(const QString &from, const QString &to);
void copy(const QString &from, const QString &to);
QStringList entries(const QString &path);
QString text(const QString &path);
QString id();
QString pluginKey(QString leaf);
QString modName(QString leaf);
QString fileVersion(QString file);
using Payload=QMap<QString,QByteArray>;
Payload unzip(const QByteArray &data, bool pluginsOnly=false);
void unpack(const QString &root,const Payload &data);
}

struct Mod {
    QString name, leaf, root, profile, importId;
    bool on=false;
};

class Store {
    QString slot(const QString &name) const;
    QString available(QString name,QString except={}) const;
    QStringList manual() const;
    void saveOrder(int mode,QStringList order);
    void recover();
    void finishRename();
    QList<Mod> scan(QString base,QString name,bool enabled=false) const;
    void change(const Mod &mod,bool enabled);
public:
    QString game,live,library,active;
    explicit Store(QString root);
    void closed() const;
    bool ready() const;
    QStringList names() const;
    void checkNewName(const QString &name) const {available(name);}
    int sortMode() const;
    QStringList ordered() const;
    void reorder(QString name,int delta);
    void sort(int mode);
    void create(QString name,QString source={},const fs::Payload &payload={});
    void activate(QString name);
    void rename(QString name,QString next);
    void remove(QString name);
    void restore(QString key,QString name);
    fs::Array packs(bool deleted=false) const;
    QList<Mod> contents(QString name) const;
    QMap<QString,Mod> inventory() const;
    QMap<QString,QList<Mod>> copies() const;
    void removeMod(QString name,QString profile,const QStringList &dependents);
    void toggle(QString name,bool enable);
    void importFile(QString leaf,const QByteArray &data);
};
