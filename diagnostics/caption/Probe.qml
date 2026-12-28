import QtQuick
import QtQuick.Controls.Basic

ApplicationWindow {
    id: win
    width: 900
    height: 480
    minimumWidth: 760
    minimumHeight: 420
    title: "Caption probe — " + variant
    color: light ? "#eff2f5" : "#242933"
    Binding {
        target: win
        property: "topPadding"
        value: 0
        when: overridePadding
    }
    Rectangle {
        id: sidebar
        objectName: "window-brand"
        anchors { left: parent.left; top: parent.top; bottom: parent.bottom }
        width: 180
        color: light ? "#ffffff" : "#2e3440"
        Text {
            anchors.centerIn: parent
            color: light ? "#1f2328" : "#eceff4"
            text: "Sidebar\nTop padding: " + win.topPadding + "\nSafe top: " + win.contentItem.SafeArea.margins.top
        }
    }
    Column {
        objectName: "window-header"
        anchors { left: sidebar.right; leftMargin: 24; verticalCenter: parent.verticalCenter }
        spacing: 16
        Text {
            color: light ? "#1f2328" : "#eceff4"
            text: win.title + "\nHover over the window controls. Compare the bitmap samples below."
        }
        Repeater {
            model: samples
            delegate: Rectangle {
                required property var modelData
                width: 500
                height: 54
                color: modelData.base
                Text {
                    anchors { left: parent.left; leftMargin: 12; verticalCenter: parent.verticalCenter }
                    color: modelData.ink
                    text: modelData.label
                }
                Rectangle {
                    anchors.right: parent.right
                    height: parent.height
                    width: 86
                    color: modelData.result
                    Text { anchors.centerIn: parent; text: "—"; color: modelData.ink; font.pixelSize: 24 }
                }
            }
        }
    }
}
