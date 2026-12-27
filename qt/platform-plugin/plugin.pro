# Build only the Windows platform plugin against the pinned SDK's private headers.
TEMPLATE = lib
TARGET = qwindows
CONFIG += release plugin c++17
QMAKE_LFLAGS += -Wl,--no-insert-timestamp
QT += core-private gui-private opengl-private
DEFINES += QT_NO_CAST_FROM_ASCII
BASE = $$OUT_PWD/qtbase-everywhere-src-6.11.3/src
WINDOWS = $$BASE/plugins/platforms/windows
INCLUDEPATH += $$WINDOWS $$BASE/3rdparty/wintab $$OUT_PWD/Vulkan-Headers-1.4.321/include
SOURCES += $$files($$WINDOWS/*.cpp) $$files($$WINDOWS/uiautomation/*.cpp)
HEADERS += $$files($$WINDOWS/*.h) $$files($$WINDOWS/uiautomation/*.h)
RESOURCES += cursors.qrc openglblacklists.qrc
LIBS += -ladvapi32 -ldwmapi -lgdi32 -luxtheme -limm32 -lole32 -loleaut32 \
    -lsetupapi -lshell32 -lshlwapi -luser32 -lwinmm -lwinspool -lwtsapi32 \
    -lshcore -lcomdlg32 -ld3d9 -lruntimeobject -luuid
