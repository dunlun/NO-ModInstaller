import QtQuick
import QtQuick.Window

Item {
    id:flight
    clip:true
    property real phase:0.584
    property bool animate:!testing
    property var paletteColors:[]
    readonly property color accent:paletteColors.length===10?paletteColors[6]:"#62edcf"
    readonly property color hot:paletteColors.length===10?paletteColors[4]:"#ecf2fa"
    readonly property bool effectsRunning:animate && visible && !!Window.window && Window.window.visibility!==Window.Minimized
    objectName:"flight"
    property int route:0
    readonly property bool reverse:route%2===1
    readonly property real distance:width+jet.width*2.35
    readonly property real rise:route<2?0:height*0.52
    SequentialAnimation {
        running:flight.animate
        paused:running && (!flight.visible || !flight.Window.window || flight.Window.window.visibility===Window.Minimized)
        loops:Animation.Infinite
        NumberAnimation {
            target:flight;property:"phase";from:0;to:1
            duration:Math.max(3250,flight.distance*3.5)
        }
        PauseAnimation {duration:15000}
        ScriptAction {script:flight.route=(flight.route+1)%4}
    }
    Canvas {
        anchors.fill:parent
        onWidthChanged:requestPaint()
        onHeightChanged:requestPaint()
        onPaint:{
            const c=getContext("2d");c.reset()
            const fade=c.createLinearGradient(0,0,width,0)
            fade.addColorStop(0,"#002f565e");fade.addColorStop(0.5,"#66305660");fade.addColorStop(1,"#66395f69")
            c.strokeStyle=fade;c.lineWidth=1;c.beginPath()
            for(let x=width-12.5;x>0;x-=24){c.moveTo(x,0);c.lineTo(x,height)}
            for(let y=Math.floor(height/2)%24+0.5;y<height;y+=24){c.moveTo(0,y);c.lineTo(width,y)}
            c.stroke()
        }
    }
    Item {
        id:jet
        objectName:"ifrit"
        width:height*1540/1140;height:flight.height*(flight.route<2?0.84:0.62)
        // Begin with the nose outside the left edge, end after both trails exit.
        readonly property real forwardX:-width+flight.distance*flight.phase
        x:flight.reverse?flight.width-width-forwardX:forwardX
        y:(flight.height-height)/2+flight.rise*(0.5-flight.phase)*(flight.reverse?-1:1)
        rotation:(flight.reverse?180:0)-Math.atan2(flight.rise,flight.distance)*180/Math.PI
        Repeater {
            model:[-1,1]
            delegate:Item {
                required property int modelData
                x:jet.width*0.155;y:jet.height*(0.5+modelData*0.072)
                Rectangle {
                    anchors.right:parent.right;anchors.verticalCenter:parent.verticalCenter
                    width:jet.width*0.40;height:2
                    gradient:Gradient {
                        orientation:Gradient.Horizontal
                        GradientStop {position:0;color:Qt.rgba(flight.accent.r,flight.accent.g,flight.accent.b,0)}
                        GradientStop {position:0.8;color:Qt.rgba(flight.accent.r,flight.accent.g,flight.accent.b,0.46)}
                        GradientStop {position:1;color:flight.accent}
                    }
                }
                Rectangle {
                    anchors.right:parent.right;anchors.verticalCenter:parent.verticalCenter
                    width:jet.width*0.34;height:jet.height*0.066;radius:height/2
                    transformOrigin:Item.Right
                    SequentialAnimation on scale {
                        running:flight.effectsRunning;loops:Animation.Infinite
                        NumberAnimation {to:modelData<0?1.07:0.94;duration:180}
                        NumberAnimation {to:modelData<0?0.93:1.07;duration:240}
                        NumberAnimation {to:1;duration:300}
                    }
                    gradient:Gradient {
                        orientation:Gradient.Horizontal
                        GradientStop {position:0;color:Qt.rgba(flight.accent.r,flight.accent.g,flight.accent.b,0)}
                        GradientStop {position:0.85;color:Qt.rgba(flight.accent.r,flight.accent.g,flight.accent.b,0.71)}
                        GradientStop {position:1;color:flight.hot}
                    }
                }
            }
        }
        Image {
            objectName:"jet-art"
            anchors.fill:parent
            source:flight.paletteColors.length===10?backend.jetImage(flight.paletteColors[1],flight.paletteColors[2],
                flight.paletteColors[3],flight.paletteColors[4],flight.paletteColors[6]):""
            sourceSize.width:616;sourceSize.height:456;mipmap:true
        }
    }
}
