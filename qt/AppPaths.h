#pragma once
#include <QtCore>

namespace AppPaths {
inline bool portable() {
    static const bool enabled=QFileInfo(QCoreApplication::applicationDirPath()+"/portable.flag").isFile();
    return enabled;
}
inline QString data() {return QCoreApplication::applicationDirPath()+"/data";}
inline QString cache() {
    if(portable()) return data()+"/cache";
    return QDir::fromNativeSeparators(qEnvironmentVariable("LOCALAPPDATA"))+"/NO-ModInstaller/cache";
}
inline QSettings settings() {
    if(portable()) return QSettings(data()+"/settings.ini",QSettings::IniFormat);
    return QSettings("HKEY_CURRENT_USER\\Software\\dunlun\\NO-ModInstaller",QSettings::NativeFormat);
}
}
