QT += quick quickcontrols2
CONFIG += release c++17 console
TARGET = CaptionProbe
SOURCES = main.cpp
RESOURCES = probe.qrc
LIBS += -lgdi32 -lmsimg32 -ldwmapi

# Copy this directory alone for a standalone stock-Qt reproducer.
exists(../../qt/WindowDecoration.cpp) {
    DEFINES += WITH_DNL_FRAME
    INCLUDEPATH += ../../qt
    SOURCES += ../../qt/WindowDecoration.cpp
    HEADERS += ../../qt/WindowDecoration.h
    LIBS += -lcomctl32
}
