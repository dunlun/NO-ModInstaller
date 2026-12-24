// Render the same vector artwork at Windows taskbar and Explorer sizes.
#include <QBuffer>
#include <QDataStream>
#include <QFile>
#include <QPainter>
#include <QSvgRenderer>
int main(int argc,char **argv) {
    if(argc!=3) return 1;
    QSvgRenderer svg(QString::fromLocal8Bit(argv[1]));
    QFile file(QString::fromLocal8Bit(argv[2]));
    if(!svg.isValid() || !file.open(QIODevice::WriteOnly)) return 2;
    QDataStream out(&file);
    out.setByteOrder(QDataStream::LittleEndian);
    const QList<int> sizes{16,24,32,48,64,128,256};
    out<<quint16(0)<<quint16(1)<<quint16(sizes.size());
    QByteArray images;
    for(int size:sizes) {
        QImage canvas(512,512,QImage::Format_ARGB32_Premultiplied);
        canvas.fill(Qt::transparent);
        QPainter painter(&canvas);
        svg.render(&painter);
        painter.end();
        QBuffer png;
        png.open(QIODevice::WriteOnly);
        if(!canvas.scaled(size,size,Qt::IgnoreAspectRatio,Qt::SmoothTransformation).save(&png,"PNG")) return 3;
        out<<quint8(size)<<quint8(size)<<quint16(0)<<quint16(1)<<quint16(32)
           <<quint32(png.size())<<quint32(6+16*sizes.size()+images.size());
        images+=png.data();
    }
    return file.write(images)==images.size()?0:4;
}
