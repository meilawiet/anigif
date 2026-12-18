using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

internal static partial class Renderer
{
    public static Bitmap Draw(CapturedFrames frames,Cut cut,StepFrame step,Size size,List<RectangleF> boxes)
    {
        var output=new Bitmap(size.Width,size.Height,PixelFormat.Format24bppRgb);
        try{
            using(var src=frames.Read(cut.Cells[step.Index-1].Source))
            using(var g=Graphics.FromImage(output))
            using(var attr=new ImageAttributes()){
                Rectangle crop=cut.Crop;
                double t=step.Progress,zoom=1,x=.5,y=.5;
                if(cut.Effect==1 && t>=.55){
                    zoom=1.38;
                    double kick=.15*Math.Max(0,1-(t-.55)*2.3);
                    x+=kick*Math.Cos(step.Index*2.9);y+=kick*Math.Sin(step.Index*2.2);
                }
                if(cut.Effect==2 || cut.Effect==5)zoom=1+(cut.Effect==2?.26:.6)*t*t*(3-2*t);
                if(cut.Filter>1){
                    var tone=new ColorMatrix();
                    if(cut.Filter==2){tone.Matrix00=1.07f;tone.Matrix11=1.01f;tone.Matrix22=.88f;tone.Matrix40=.03f;}
                    if(cut.Filter==3){tone.Matrix00=.89f;tone.Matrix11=1.02f;tone.Matrix22=1.10f;}
                    if(cut.Filter==4){tone.Matrix00=tone.Matrix11=tone.Matrix22=1.18f;tone.Matrix40=tone.Matrix41=tone.Matrix42=-.08f;}
                    attr.SetColorMatrix(tone);
                }
                if(cut.Filter==1 || cut.Effect==2 && t>0){
                    float v=cut.Filter==1?1:(float)Math.Min(1,t*1.6);
                    var m=new ColorMatrix();
                    m.Matrix00=1-.7f*v;m.Matrix01=m.Matrix02=.3f*v;
                    m.Matrix11=1-.41f*v;m.Matrix10=m.Matrix12=.59f*v;
                    m.Matrix22=1-.89f*v;m.Matrix20=m.Matrix21=.11f*v;
                    attr.SetColorMatrix(m);
                }
                double shake=cut.Shake*.012;
                zoom*=cut.Zoom*.01*(1+shake);
                var area=new RectangleF((float)(crop.X+crop.Width*(1-1/zoom)*x),
                    (float)(crop.Y+crop.Height*(1-1/zoom)*y),(float)(crop.Width/zoom),(float)(crop.Height/zoom));
                if(cut.Shake>0){
                    area.Offset((float)(area.Width*shake*.47*Math.Sin(step.Index*2.37)),
                        (float)(area.Height*shake*.47*Math.Cos(step.Index*2.81)));
                }
                if(!cut.Motion.IsEmpty && cut.Cells[step.Index-1].Source!=cut.StillSource){
                    // Composite in source coordinates, before mirror, crop or camera movement.
                    using(var still=frames.Read(cut.StillSource))
                    using(var frozen=Graphics.FromImage(src)){
                        frozen.ExcludeClip(cut.Motion);
                        frozen.DrawImageUnscaled(still,0,0);
                    }
                }
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                attr.SetWrapMode(WrapMode.TileFlipXY);
                if(cut.Mirror){g.TranslateTransform(size.Width,0);g.ScaleTransform(-1,1);}
                var raw=cut.Turns%2==0?size:new Size(size.Height,size.Width);
                if(cut.Turns==1)g.TranslateTransform(size.Width,0);
                if(cut.Turns==2)g.TranslateTransform(size.Width,size.Height);
                if(cut.Turns==3)g.TranslateTransform(0,size.Height);
                if(cut.Turns!=0)g.RotateTransform(90*cut.Turns);
                g.DrawImage(src,new Rectangle(Point.Empty,raw),area.X,area.Y,area.Width,area.Height,GraphicsUnit.Pixel,attr);
                g.ResetTransform();
                g.PixelOffsetMode=PixelOffsetMode.Default;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(cut.Lines>0)SpeedLines(g,size,cut,step.Index);
                foreach(var d in cut.Stickers)
                    if(step.Index>=d.From && step.Index<=d.To)DrawSticker(g,d,size);
                foreach(Title title in cut.Titles){
                    RectangleF box=RectangleF.Empty;
                    if(title.From<=step.Index && title.To>=step.Index && !string.IsNullOrWhiteSpace(title.Text))
                        box=DrawText(g,size,title);
                    if(boxes!=null)boxes.Add(box);
                }
                if(cut.Effect==2 && t>=.55)DrawText(g,size,new Title{Text="……",Style=1,Y=.16f,Size=16});
            }
            return output;
        }catch{output.Dispose();throw;}
    }

    public static RectangleF DrawText(Graphics g,Size size,Title title)
    {
        Color[] colors={Color.White,Color.White,Color.FromArgb(255,221,77),Color.FromArgb(255,167,188),Color.FromArgb(225,45,57)};
        float px=Math.Max(2,Math.Min(size.Height,size.Width)*title.Size/100f);
        using(var family=new FontFamily("Microsoft YaHei UI"))
        using(var path=new GraphicsPath())
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            // Lay out at a larger scale so small GIFs have the same line breaks.
            var box=new RectangleF(0,0,Math.Max(16,size.Width*9.2f),100000);
            path.AddString(title.Text,family,(int)FontStyle.Bold,px*10,box,fmt);
            var b=path.GetBounds();
            if(b.Width<=0 || b.Height<=0)return RectangleF.Empty;
            float scale=Math.Min(.1f,Math.Min(size.Width*.92f/b.Width,size.Height*.85f/b.Height));
            float w=b.Width*scale,h=b.Height*scale;
            float pad=Math.Min(px*.19f,Math.Min((size.Width-w)/2,(size.Height-h)/2));
            float left=Math.Max(pad,Math.Min(size.Width-w-pad,size.Width*title.X-w/2));
            float top=Math.Max(pad,Math.Min(size.Height-h-pad,size.Height*title.Y-h/2));
            using(var mat=new Matrix(scale,0,0,scale,left-b.Left*scale,top-b.Top*scale))path.Transform(mat);
            var rect=new RectangleF(left-pad,top-pad,w+pad*2,h+pad*2);
            if(title.Style==0){
                rect.X=0;rect.Width=size.Width;
                if(rect.Bottom>=size.Height-.001f || title.Y>=.9f)rect.Height=size.Height-rect.Y;
                using(var fill=new SolidBrush(Color.FromArgb(162,0,0,0)))g.FillRectangle(fill,rect);
            }else{
                using(var pen=new Pen(title.Style>=3?Color.White:Color.FromArgb(36,25,30),Math.Max(.8f,px*scale*1.45f))){
                    pen.LineJoin=LineJoin.Round;g.DrawPath(pen,path);
                }
            }
            using(var brush=new SolidBrush(colors[title.Style]))g.FillPath(brush,path);
            return rect;
        }
    }
}