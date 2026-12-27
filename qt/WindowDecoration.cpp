#include "WindowDecoration.h"
#include <QQuickItem>
#include <QTimer>

#if defined(Q_OS_WIN) && QT_VERSION >= QT_VERSION_CHECK(6, 9, 0)
#define DML_WINDOWS_FRAME
#include <qt_windows.h>
#include <commctrl.h>
#include <dwmapi.h>
#include <windowsx.h>
#include <QOperatingSystemVersion>
#include <QGuiApplication>
#include <QStyleHints>
#include <QScopedValueRollback>

struct WindowsFrame {
    static bool supported() {
        HIGHCONTRASTW contrast{sizeof(HIGHCONTRASTW),0,nullptr};
        return QOperatingSystemVersion::current() >= QOperatingSystemVersion::Windows11
            && SystemParametersInfoW(SPI_GETHIGHCONTRAST,sizeof(contrast),&contrast,0)
            && !(contrast.dwFlags & HCF_HIGHCONTRASTON);
    }

    static int border(HWND h) {
        const UINT dpi = GetDpiForWindow(h);
        return GetSystemMetricsForDpi(SM_CYSIZEFRAME,dpi)
             + GetSystemMetricsForDpi(SM_CXPADDEDBORDER,dpi);
    }

    static LRESULT CALLBACK procedure(HWND h, UINT message, WPARAM w, LPARAM l,
                                      UINT_PTR id, DWORD_PTR data) {
        auto &d = *reinterpret_cast<WindowDecoration *>(data);
        if (message == WM_NCDESTROY) {
            RemoveWindowSubclass(h,procedure,id);
            return DefSubclassProc(h,message,w,l);
        }
        if (message == WM_SETTINGCHANGE || message == WM_THEMECHANGED ||
            message == WM_DWMCOMPOSITIONCHANGED || message == WM_DPICHANGED)
            QTimer::singleShot(0,&d,&WindowDecoration::refresh);
        if (message == WM_CLOSE && !d.window->property("operationBusy").toBool())
            d.savePlacement();

        if (!d.extended)
            return DefSubclassProc(h,message,w,l);

        if (message == WM_NCHITTEST) {
            POINT p{GET_X_LPARAM(l),GET_Y_LPARAM(l)};
            ScreenToClient(h,&p);
            RECT client{};
            GetClientRect(h,&client);
            if (!PtInRect(&client,p))
                return DefWindowProcW(h,message,w,l);
            // Qt refreshes its caption overlay on hover. Do not send clicks
            // through both Qt's button handler and the native system handler.
            if (!(GetKeyState(VK_LBUTTON) & 0x8000) && !(GetKeyState(VK_RBUTTON) & 0x8000))
                DefSubclassProc(h,message,w,l);
            const int edge = border(h);
            const int height = edge + GetSystemMetricsForDpi(SM_CYCAPTION,GetDpiForWindow(h));
            // Match the Windows platform plugin's 3:2 caption cell aspect ratio.
            const int cell = height * 3 / 2;
            const int right = client.right - p.x;
            if (p.y < height && right <= 3*cell)
                return right <= cell ? HTCLOSE : right <= 2*cell ? HTMAXBUTTON : HTMINBUTTON;
            if (!IsZoomed(h) && p.y < edge) {
                if (p.x < edge) return HTTOPLEFT;
                if (p.x >= client.right-edge) return HTTOPRIGHT;
                return HTTOP;
            }
            const auto scale = d.window->devicePixelRatio();
            return d.draggable(QPointF(p.x/scale,p.y/scale)) ? HTCAPTION : HTCLIENT;
        }
        return DefSubclassProc(h,message,w,l);
    }
};
#endif

WindowDecoration::WindowDecoration(QSettings &settings, bool testing)
    : prefs(settings), test(testing),
      requested(testing || settings.value("IntegratedDecoration",true).toBool()) {}

void WindowDecoration::initialize(QQuickWindow *mainWindow) {
    window = mainWindow;
    branding = window->findChild<QQuickItem *>("window-brand");
    header = window->findChild<QQuickItem *>("window-header");
    connect(window,&QObject::destroyed,this,[this]{ window = nullptr; });
#ifdef DML_WINDOWS_FRAME
    nativeFlags = window->flags();
    HWND h = reinterpret_cast<HWND>(window->winId());
    if (!SetWindowSubclass(h,WindowsFrame::procedure,1,reinterpret_cast<DWORD_PTR>(this)))
        return;
    connect(window,&QWindow::windowStateChanged,this,&WindowDecoration::refresh);
    connect(window,&QWindow::screenChanged,this,&WindowDecoration::refresh);
    connect(window,&QWindow::safeAreaMarginsChanged,this,&WindowDecoration::refresh);
    refresh();
    if (!test) {
        const auto saved = prefs.value("WindowPlacement").toRect();
        if (saved.isValid()) {
            WINDOWPLACEMENT placement{};
            placement.length = sizeof(placement);
            placement.rcNormalPosition = {saved.x(),saved.y(),saved.x()+saved.width(),saved.y()+saved.height()};
            placement.showCmd = SW_HIDE;
            SetWindowPlacement(h,&placement);
            if (prefs.value("WindowMaximized").toBool())
                window->setWindowState(Qt::WindowMaximized);
        }
    }
#endif
}

void WindowDecoration::savePlacement() {
#ifdef DML_WINDOWS_FRAME
    if (test) return;
    WINDOWPLACEMENT p{};
    p.length = sizeof(p);
    if (!GetWindowPlacement(reinterpret_cast<HWND>(window->winId()),&p)) return;
    const auto &r = p.rcNormalPosition;
    prefs.setValue("WindowPlacement",QRect(r.left,r.top,r.right-r.left,r.bottom-r.top));
    prefs.setValue("WindowMaximized",p.showCmd == SW_SHOWMAXIMIZED || (p.flags & WPF_RESTORETOMAXIMIZED));
#endif
}

bool WindowDecoration::draggable(const QPointF &point) const {
    if (!header || !branding || window->property("headerBlocked").toBool()) return false;
    const auto brand = branding->mapRectToScene(branding->boundingRect());
    if (point.x() < brand.right() && point.y() < brand.bottom()) return true;
    if (point.y() > header->mapRectToScene(header->boundingRect()).bottom()) return false;
    for (auto *item : header->childItems()) {
        if (item->isVisible() && item->objectName() != "window-heading"
            && item->contains(item->mapFromScene(point))) return false;
    }
    return true;
}

void WindowDecoration::setIntegrated(bool value) {
    if (!available || requested == value) return;
    requested = value;
    refresh();
    if (!test) prefs.setValue("IntegratedDecoration",requested);
}

void WindowDecoration::setLight(bool value) {
    light = value;
    if (window) refresh();
}

void WindowDecoration::refresh() {
#ifdef DML_WINDOWS_FRAME
    if (!window || refreshing) return;
    QScopedValueRollback<bool> guard(refreshing,true);
    HWND h = reinterpret_cast<HWND>(window->winId());
    available = WindowsFrame::supported();
    const bool enable = integrated();
    auto *hints = QGuiApplication::styleHints();
    if (enable)
        hints->setColorScheme(light ? Qt::ColorScheme::Light : Qt::ColorScheme::Dark);
    else if (extended)
        hints->unsetColorScheme();
    if (extended != enable) {
        extended = enable;
        auto flags = nativeFlags;
        if (enable) {
            flags |= Qt::ExpandedClientAreaHint | Qt::NoTitleBarBackgroundHint
                   | Qt::CustomizeWindowHint | Qt::WindowSystemMenuHint
                   | Qt::WindowMinMaxButtonsHint | Qt::WindowCloseButtonHint;
            // Keep WS_CAPTION for DWM transitions. The plugin skips our QML branding.
            flags |= Qt::WindowTitleHint;
        }
        window->setProperty("_dmlHideCaptionBranding",enable);
        window->setFlags(flags);
        SetWindowPos(h,nullptr,0,0,0,0,SWP_NOACTIVATE | SWP_NOZORDER | SWP_NOMOVE |
                     SWP_NOSIZE | SWP_FRAMECHANGED);
    }
    if (available && !extended) {
        const BOOL dark = !light;
        constexpr DWORD immersiveDarkMode = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE
        DwmSetWindowAttribute(h,immersiveDarkMode,&dark,sizeof(dark));
    }
    const int height = WindowsFrame::border(h) + GetSystemMetricsForDpi(SM_CYCAPTION,GetDpiForWindow(h));
    inset = extended ? qMax(window->safeAreaMargins().top(),qCeil(height/window->devicePixelRatio())) : 0;
    if (extended) InvalidateRect(h,nullptr,FALSE);
    emit changed();
#endif
}
