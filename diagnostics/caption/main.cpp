#include <QGuiApplication>
#include <QCryptographicHash>
#include <QFile>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QQuickItem>
#include <QQuickStyle>
#include <QQuickWindow>
#include <QStyleHints>
#include <QPainter>
#include <QTimer>
#include <qt_windows.h>
#include <dwmapi.h>
#ifdef WITH_DNL_FRAME
#include "WindowDecoration.h"
#endif

// Use the same QPainter -> HBITMAP path as QWindowsWindow::updateCustomTitlebar.
// Read the actual DIB bytes before selecting the bitmap into a DC. AlphaBlend
// exercises the Win32 AC_SRC_ALPHA contract independently of desktop composition.
static QVariantMap sample(bool white, bool premultiplied)
{
    const QColor base(white ? "#242933" : "#eff2f5");
    const QColor brush = white ? QColor(255,255,255,64) : QColor(0,0,0,32);
    QImage image(8,8,premultiplied ? QImage::Format_ARGB32_Premultiplied : QImage::Format_ARGB32);
    image.fill(Qt::transparent);
    QPainter painter(&image);
    painter.fillRect(image.rect(),brush);
    painter.end();
    HBITMAP bitmap=image.toHBITMAP();
    BITMAP bm{};
    if (!bitmap || !GetObjectW(bitmap,sizeof(bm),&bm) || !bm.bmBits || bm.bmBitsPixel!=32)
        qFatal("Expected a readable 32-bit DIB section");
    const auto *pixel=static_cast<const uchar *>(bm.bmBits);
    const int r=pixel[2],g=pixel[1],b=pixel[0],a=pixel[3];
    HDC src=CreateCompatibleDC(nullptr),dst=CreateCompatibleDC(nullptr);
    HBITMAP target=CreateBitmap(8,8,1,32,nullptr);
    HGDIOBJ oldSrc=SelectObject(src,bitmap),oldDst=SelectObject(dst,target);
    RECT rect{0,0,8,8};
    HBRUSH bg=CreateSolidBrush(RGB(base.red(),base.green(),base.blue()));
    if (!oldSrc || !oldDst || !FillRect(dst,&rect,bg) ||
        !AlphaBlend(dst,0,0,8,8,src,0,0,8,8,{AC_SRC_OVER,0,255,AC_SRC_ALPHA}))
        qFatal("Win32 bitmap composition failed");
    COLORREF rgb=GetPixel(dst,4,4);
    if (rgb==CLR_INVALID) qFatal("GetPixel failed");
    const QColor result(GetRValue(rgb),GetGValue(rgb),GetBValue(rgb));
    SelectObject(src,oldSrc);
    SelectObject(dst,oldDst);
    DeleteDC(src); DeleteDC(dst);
    DeleteObject(bg); DeleteObject(target); DeleteObject(bitmap);
    const QString label=QString("%1 %2  RGBA(%3,%4,%5,%6)  →  %7")
        .arg(white?"White":"Black",premultiplied?"premultiplied":"straight")
        .arg(r).arg(g).arg(b).arg(a).arg(result.name());
    qInfo().noquote()<<label;
    return {{"label",label},{"base",base},{"ink",white?"white":"black"},{"result",result}};
}

int main(int argc,char **argv)
{
    QGuiApplication app(argc,argv);
    QQuickStyle::setStyle("Basic");
    const auto args=app.arguments();
    const bool light=args.contains("--light"),dnl=args.contains("--dnl");
    const bool zero=args.contains("--zero") || dnl;
    qInfo()<<"Qt"<<qVersion()<<args.mid(1);
    QString renderer="UNKNOWN";
    wchar_t path[32768];
    if (auto plugin=GetModuleHandleW(L"qwindows.dll")) {
        const auto size=GetModuleFileNameW(plugin,path,32768);
        QFile dll(QString::fromWCharArray(path,size));
        QFile manifest(app.applicationDirPath()+"/plugins.txt");
        QCryptographicHash hash(QCryptographicHash::Sha256);
        if (dll.open(QIODevice::ReadOnly) && hash.addData(&dll)) {
            const auto digest=hash.result().toHex().toUpper();
            if (manifest.open(QIODevice::ReadOnly)) {
                while (!manifest.atEnd()) {
                    const auto entry=manifest.readLine().trimmed().split('=');
                    if (entry.size()==2 && entry[1]==digest)
                        renderer=QString::fromLatin1(entry[0]).toUpper();
                }
            }
            renderer+=" ["+QString::fromLatin1(digest.left(8))+"]";
        }
        qInfo().noquote()<<"Platform plugin:"<<dll.fileName()<<renderer;
    }
    QVariantList samples;
    for (bool white : {true,false})
        for (bool premultiplied : {false,true})
            samples.append(sample(white,premultiplied));
    if (args.contains("--pixels")) return 0;
    if (args.contains("--theme"))
        app.styleHints()->setColorScheme(light?Qt::ColorScheme::Light:Qt::ColorScheme::Dark);
#ifdef WITH_DNL_FRAME
    QSettings prefs(QSettings::IniFormat,QSettings::UserScope,"DNL","CaptionProbe");
    WindowDecoration decoration(prefs,true);
#else
    if (dnl) qFatal("--dnl requires building in the launcher repository");
#endif
    QQmlApplicationEngine engine;
    auto *ctx=engine.rootContext();
    ctx->setContextProperty("light",light);
    ctx->setContextProperty("samples",samples);
    ctx->setContextProperty("variant",renderer+" / "+(args.size()>1?args.mid(1).join(' '):"Qt defaults"));
    ctx->setContextProperty("overridePadding",zero);
    engine.load(QUrl("qrc:/Probe.qml"));
    if (engine.rootObjects().isEmpty()) return 1;
    auto *w=qobject_cast<QQuickWindow *>(engine.rootObjects().first());
    if (!dnl) {
        if (args.contains("--imperative")) w->setProperty("topPadding",0);
        w->setFlag(Qt::ExpandedClientAreaHint);
        w->setFlag(Qt::NoTitleBarBackgroundHint);
        if (args.contains("--dwm")) {
            const BOOL dark=!light;
            qInfo()<<"DWM result"<<DwmSetWindowAttribute(reinterpret_cast<HWND>(w->winId()),20,&dark,sizeof(dark));
        }
    }
#ifdef WITH_DNL_FRAME
    else {
        decoration.setLight(light);
        decoration.initialize(w);
    }
#endif
    w->show();
    QTimer::singleShot(500,w,[w,zero,args] {
        auto *bar=w->findChild<QQuickItem *>("window-brand");
        const auto top=bar->mapToScene({0,0}).y();
        qInfo()<<"Safe top"<<w->safeAreaMargins().top()<<"padding"<<w->property("topPadding").toReal()<<"sidebar y"<<top;
        if (args.contains("--check")) QCoreApplication::exit(zero && top!=0 ? 2 : 0);
    });
    return app.exec();
}
