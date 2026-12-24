import QtQuick
import QtQuick.Window

Item {
    id:flight
    clip:true
    property real phase:0.584
    property bool animate:!testing
    objectName:"flight"
    readonly property bool moving:visible && Window.window && Window.window.visibility!==Window.Minimized && !backend.busy
    NumberAnimation on phase {
        from:0;to:1;duration:Math.max(6500,(flight.width+jet.width*2.35)*7)
        running:flight.animate && flight.moving;loops:Animation.Infinite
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
        width:height*216/164;height:flight.height*0.84
        // Begin with the nose outside the left edge, end after both trails exit.
        x:-width+(flight.width+width*2.35)*flight.phase
        y:(flight.height-height)/2+flight.height*0.059*Math.sin(flight.phase*Math.PI*2)
        rotation:-5+4*Math.cos(flight.phase*Math.PI*2)
        Repeater {
            model:[-1,1]
            delegate:Item {
                required property int modelData
                x:jet.width*0.068;y:jet.height*(0.5+modelData*0.079)
                Rectangle {
                    anchors.right:parent.right;anchors.verticalCenter:parent.verticalCenter
                    width:jet.width*1.35;height:2
                    gradient:Gradient {
                        orientation:Gradient.Horizontal
                        GradientStop {position:0;color:"#006deacb"}
                        GradientStop {position:0.8;color:"#776deacb"}
                        GradientStop {position:1;color:"#d4fffc"}
                    }
                }
                Rectangle {
                    anchors.right:parent.right;anchors.verticalCenter:parent.verticalCenter
                    width:jet.width*0.36;height:jet.height*0.066;radius:height/2
                    gradient:Gradient {
                        orientation:Gradient.Horizontal
                        GradientStop {position:0;color:"#0030eacc"}
                        GradientStop {position:0.85;color:"#b549ffdf"}
                        GradientStop {position:1;color:"#efffff"}
                    }
                }
            }
        }
        Image {anchors.fill:parent;source:"qrc:/ifrit.svg";sourceSize.width:432;sourceSize.height:328;mipmap:true}
    }
}
