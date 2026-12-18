using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal static partial class Renderer
{
    static void SpeedLines(Graphics g,Size size,Cut cut,int frame)
    {
        // Stable radial spacing with a short pulse along the length of each ray.
        var rand=new Random(842);
        float w=size.Width*.5f,h=size.Height*.5f;
        var origin=g.Save();
        g.TranslateTransform(w,h);
        using(var brush=new SolidBrush(Color.FromArgb(190,
            new[]{Color.White,Color.FromArgb(36,19,31),Color.FromArgb(255,201,88)}[cut.LineColor]))){
            int count=cut.Lines*18;
            for(int i=0;i<count;i++){
                double a=(i+rand.NextDouble()*.75)*2*Math.PI/count;
                float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
                float edge=Math.Min(w/Math.Max(.0001f,Math.Abs(dx)),h/Math.Max(.0001f,Math.Abs(dy)));
                float inset=edge*(float)(.48+.43*rand.NextDouble()+.055*Math.Sin(frame*1.32+i));
                float outer=edge*1.07f,thick=edge*(float)(.003+.014*rand.NextDouble());
                g.FillPolygon(brush,new[]{new PointF(inset*dx,inset*dy),
                    new PointF(outer*dx-dy*thick,outer*dy+dx*thick),
                    new PointF(outer*dx+dy*thick,outer*dy-dx*thick)});
            }
        }
        g.Restore(origin);
    }
    static void DrawSticker(Graphics g,Decal d,Size size)
    {
        lock(d.Image){
            DrawStickerLocked(g,d,size);
        }
    }
    static void DrawStickerLocked(Graphics g,Decal d,Size size)
    {
        var r=d.Box(size);
        var dst=new[]{new PointF(r.Left,r.Top),new PointF(r.Right,r.Top),new PointF(r.Left,r.Bottom)};
        using(var a=new ImageAttributes()){
            var m=new ColorMatrix();m.Matrix33=d.Opacity/100f;a.SetColorMatrix(m);
            g.DrawImage(d.Image,dst,new RectangleF(0,0,d.Image.Width,d.Image.Height),GraphicsUnit.Pixel,a);
        }
    }
    public static Bitmap Symbol(int kind)
    {
        var bmp=new Bitmap(400,400,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(bmp))
        using(var path=new GraphicsPath())
        using(var border=new Pen(Color.White,6){LineJoin=LineJoin.Round}){
            g.ScaleTransform(4,4);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var color=Color.FromArgb(242,60,91);
            if(kind==0){
                path.AddBezier(50,90,-39,27,29,-10,50,27);
                path.AddBezier(50,27,71,-10,139,27,50,90);
            }else if(kind==1){
                color=Color.FromArgb(255,179,28);
                path.AddPolygon(new[]{new Point(40,6),new Point(51,40),new Point(78,50),new Point(51,61),
                    new Point(40,94),new Point(29,61),new Point(4,50),new Point(29,40)});
                path.AddPolygon(new[]{new Point(79,4),new Point(84,17),new Point(96,21),new Point(84,26),
                    new Point(79,39),new Point(74,26),new Point(62,21),new Point(74,17)});
            }else if(kind==2){
                color=Color.FromArgb(74,161,241);
                path.AddBezier(50,6,40,29,19,43,19,62);
                path.AddBezier(19,62,19,105,81,105,81,62);
                path.AddBezier(81,62,81,43,60,29,50,6);
            }else if(kind==3){
                for(int i=0;i<4;i++){
                    using(var arm=new GraphicsPath())
                    using(var matrix=new Matrix()){
                        arm.AddBezier(10,38,37,38,38,31,38,10);
                        arm.AddBezier(38,10,47,46,42,47,10,38);
                        matrix.RotateAt(i*90,new PointF(50,50));arm.Transform(matrix);
                        path.AddPath(arm,false);
                    }
                }
            }else{
                if(kind==4)color=Color.FromArgb(255,178,30);
                using(var family=new FontFamily("Arial"))
                using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                    path.AddString(kind==4?"?":"!",family,(int)FontStyle.Bold,101,new PointF(50,50),format);
            }
            g.DrawPath(border,path);
            using(var fill=new SolidBrush(color))g.FillPath(fill,path);
            if(kind==0 || kind==2)g.FillEllipse(Brushes.White,kind==0?21:28,kind==0?26:59,8,12);
        }
        return bmp;
    }
}