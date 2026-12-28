QT += quick quickcontrols2 network concurrent svg
CONFIG += release c++17
TARGET = DML
QMAKE_TARGET_PRODUCT = DML
QMAKE_TARGET_DESCRIPTION = "DunluN's Mod Launcher"
SOURCES = Store.cpp Engine.cpp Diagnostics.cpp main.cpp miniz.c
HEADERS = Store.h Engine.h WindowDecoration.h Languages.h AppPaths.h BuildVersion.h
SOURCES += WindowDecoration.cpp
win32:LIBS += -ldwmapi -lcomctl32
RESOURCES = app.qrc
LIBS += -lversion
RC_ICONS = launcher.ico
isEmpty(VERSION): error(Use the repository build.ps1 to supply VERSION)
DEFINES += MINIZ_NO_STDIO
