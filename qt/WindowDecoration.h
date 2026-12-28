#pragma once

#include <QObject>
#include <QSettings>
#include <QQuickWindow>

class WindowDecoration final : public QObject {
    Q_OBJECT
    Q_PROPERTY(bool supported READ supported NOTIFY changed)
    Q_PROPERTY(bool integrated READ integrated NOTIFY changed)
    Q_PROPERTY(int topInset READ topInset NOTIFY changed)
public:
    explicit WindowDecoration(QSettings &settings, bool testing);
    void initialize(QQuickWindow *window);
    bool supported() const { return available; }
    bool integrated() const { return available && requested; }
    int topInset() const { return inset; }
    Q_INVOKABLE void setIntegrated(bool value);
    Q_INVOKABLE void setLight(bool light);
signals:
    void changed();
private:
    void refresh();
    void savePlacement();
    bool draggable(const QPointF &point) const;
    QSettings &prefs;
    QQuickWindow *window = nullptr;
    QQuickItem *branding = nullptr, *header = nullptr;
    bool test, requested, available = false, light = false, extended = false;
    bool refreshing = false;
    int inset = 0;
    Qt::WindowFlags nativeFlags;
#ifdef Q_OS_WIN
    friend struct WindowsFrame;
#endif
};
