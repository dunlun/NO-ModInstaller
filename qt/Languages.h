#pragma once

#include <QCoreApplication>
#include <QDir>
#include <QLocale>
#include <QRegularExpression>
#include <QSettings>
#include <QTranslator>
#include <memory>

class Languages : public QObject {
    Q_OBJECT
    Q_PROPERTY(QVariantList choices READ choices CONSTANT)
    Q_PROPERTY(QString code READ code NOTIFY changed)

    QSettings *prefs;
    QVariantList languages;
    QMap<QString,QString> files;
    QString current="en";
    std::unique_ptr<QTranslator> translator;

    QString systemLanguage() const {
        // Qt orders full, region-specific and base tags by preference.
        for(auto tag:QLocale::system().uiLanguages()) {
            tag.replace('-','_');
            if(tag=="en" || files.contains(tag)) return tag;
        }
        return "en";
    }

public:
    explicit Languages(QSettings *settings):prefs(settings) {
        languages.append(QVariantMap{{"code","en"},{"name","English"}});
        QDir dir(QCoreApplication::applicationDirPath()+"/translations");
        const QRegularExpression pattern("^dml_([a-z]{2,3}(?:_[A-Z][a-z]{3})?(?:_[A-Z]{2}|_[0-9]{3})?)\\.qm$");
        for(const auto &file:dir.entryList({"dml_*.qm"},QDir::Files,QDir::Name)) {
            const auto code=pattern.match(file).captured(1);
            const QLocale locale(code);
            if(code.isEmpty() || code=="en" || locale.language()==QLocale::C) continue;
            QTranslator probe;
            if(!probe.load(dir.filePath(file)) || probe.isEmpty()) continue;
            QString name=locale.nativeLanguageName();
            if(name.isEmpty()) name=QLocale::languageToString(locale.language());
            if(locale.language()==QLocale::Russian) name[0]=name.at(0).toUpper();
            if(code.contains('_')) name+=" ("+code+")";
            files.insert(code,dir.filePath(file));
            languages.append(QVariantMap{{"code",code},{"name",name}});
        }
        if(prefs) {
            auto saved=prefs->value("Language").toString();
            if(saved=="ENG" || saved=="RUS") {
                saved=saved=="RUS"?"ru":"en";
                prefs->setValue("Language",saved);
            }
            select(saved.isEmpty()?systemLanguage():saved);
        }
    }

    QVariantList choices() const {return languages;}
    QString code() const {return current;}
    Q_INVOKABLE void select(QString code) {
        if(code==current) return;
        std::unique_ptr<QTranslator> next;
        if(code!="en") {
            if(!files.contains(code)) return;
            next=std::make_unique<QTranslator>();
            if(!next->load(files.value(code)) || next->isEmpty()) return;
        }
        if(translator) QCoreApplication::removeTranslator(translator.get());
        translator=std::move(next);
        current=code;
        if(translator) QCoreApplication::installTranslator(translator.get());
        emit changed();
    }
    Q_INVOKABLE void save() {
        if(prefs) prefs->setValue("Language",current);
    }
signals:
    void changed();
};
