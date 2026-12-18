using System;
using System.Collections.Generic;
using System.Drawing;

// All indices in the editor are one-based; Source is a zero-based cache offset.
internal class SpanLayer
{
    public int From,To;
    public void Splice(int pos,bool duplicate)
    {
        if(duplicate){
            if(From>pos)From++;
            if(To>=pos)To++;
        }else{
            if(From>pos)From--;
            if(To>=pos)To--;
        }
    }
}
internal sealed class Decal : SpanLayer
{
    public string Name;
    public Bitmap Image;
    public float X=.5f,Y=.5f;
    public int Scale=28,Opacity=100;
    public Decal Copy(){return (Decal)MemberwiseClone();}
    public RectangleF Box(Size s)
    {
        float z=Math.Min((float)s.Width/Image.Width,(float)s.Height/Image.Height)*Scale/100;
        float w=Image.Width*z,h=Image.Height*z;
        return new RectangleF(X*s.Width-w/2,Y*s.Height-h/2,w,h);
    }
}
internal sealed class Title : SpanLayer
{
    public string Text="";
    public float X=.5f,Y=.90f;
    public int Style,Size=10;
    public Title Copy(){return (Title)MemberwiseClone();}
}
internal struct Cell
{
    public int Source,Hold;
}
internal sealed class Cut
{
    public Cell[] Cells;
    public int Start=1,End,Current=1,Speed=2,Mode,Effect,Selected,Ratio;
    public Rectangle Crop,Motion;
    public int StillSource,Zoom=100,Shake,Lines,LineColor,StickerIndex;
    public List<Decal> Stickers=new List<Decal>();
    public Decal Sticker { get{return Stickers.Count==0?null:Stickers[StickerIndex];} }
    public int Turns,Filter;
    public Size OutputSize {get{return Turns%2==0?Crop.Size:new Size(Crop.Height,Crop.Width);}}
    public bool Mirror;
    public List<Title> Titles=new List<Title>();
    public Title Active { get{return Titles[Selected];} }
    public Cut(int n,Size size)
    {
        Cells=new Cell[n];
        for(int i=0;i<n;i++)Cells[i].Source=i;
        End=n; Crop=new Rectangle(Point.Empty,size);
        Titles.Add(new Title{From=1,To=n});
    }
    // Cell arrays are shared between revisions until a frame is edited.
    public Cut Copy()
    {
        var c=(Cut)MemberwiseClone();
        c.Stickers=Stickers.ConvertAll(d=>d.Copy());
        c.Titles=Titles.ConvertAll(t=>t.Copy());
        return c;
    }
    public bool Partial {get{return Start!=1 || End!=Cells.Length;}}
    public void ApplyRange(bool keep)
    {
        if(!Partial)return;
        int a=Start-1,b=End,n=b-a;
        var result=new Cell[keep?n:Cells.Length-n];
        if(keep)Array.Copy(Cells,a,result,0,n);
        else{
            Array.Copy(Cells,0,result,0,a);
            Array.Copy(Cells,b,result,a,Cells.Length-b);
        }
        // Map both boundaries through the number of retained cells in [0, i).
        // A layer spanning a removed middle section stays continuous at the join.
        Func<int,int> prefix=delegate(int i){
            int selected=Math.Max(0,Math.Min(i,b)-a);
            return keep?selected:i-selected;
        };
        var active=Active;var sticker=Sticker;
        Remap(Titles,prefix);Remap(Stickers,prefix);
        if(Titles.Count==0)Titles.Add(new Title{From=1,To=result.Length});
        Selected=Math.Max(0,Titles.IndexOf(active));
        StickerIndex=Math.Max(0,Stickers.IndexOf(sticker));
        Cells=result;Start=1;End=result.Length;
        Current=keep?1:Math.Min(a+1,End);
    }
    static void Remap<T>(List<T> layers,Func<int,int> prefix) where T:SpanLayer
    {
        foreach(var layer in layers){
            layer.From=prefix(layer.From-1)+1;
            layer.To=prefix(layer.To);
        }
        layers.RemoveAll(layer=>layer.From>layer.To);
    }
    public void Hold(int ms)
    {
        Cells=(Cell[])Cells.Clone();
        Cells[Current-1].Hold=ms;
    }
    public void Splice(bool duplicate)
    {
        int pos=Current;
        if(!duplicate && Start==End)return;
        var cells=new List<Cell>(Cells);
        if(duplicate) cells.Insert(pos,Cells[pos-1]);
        else cells.RemoveAt(pos-1);
        Cells=cells.ToArray();
        End+=duplicate?1:-1;
        Current=duplicate?pos+1:Math.Min(End,pos);
        Title active=Active;
        foreach(var t in Titles)t.Splice(pos,duplicate);
        var sticker=Sticker;
        foreach(var d in Stickers)d.Splice(pos,duplicate);
        Stickers.RemoveAll(d=>d.To<d.From);
        StickerIndex=Math.Max(0,Stickers.IndexOf(sticker));
        Titles.RemoveAll(t=>t.To<t.From);
        if(Titles.Count==0)Titles.Add(new Title{From=Start,To=End});
        Selected=Math.Max(0,Titles.IndexOf(active));
    }
}

internal struct StepFrame
{
    public int Index,Ms;
    public long At;
    public double Progress;
}
internal sealed class Sequence
{
    public readonly List<StepFrame> Steps=new List<StepFrame>();
    public long Duration;
    public int Position;
    public Sequence(Cut c,List<int> delays,double speed)
    {
        int mode=c.Effect==3?2:c.Effect==4?3:c.Mode;
        int n=c.End-c.Start+1;
        int count=mode==3?2*n-1:mode==2?Math.Max(n,2*n-2):n;
        if(c.Effect==3)speed*=1.75;
        // Carry rounding error across frame boundaries, respecting GIF timing.
        double total=0;
        for(int k=0;k<count;k++){
            int index=c.Start+k;
            if(mode==1)index=c.End-k;
            if(mode==2 && k>=n)index=c.End-(k-n+1);
            if(mode==3)index=c.Start+Math.Abs(n-1-k);
            var cell=c.Cells[index-1];
            double ms=delays[cell.Source]/speed+cell.Hold;
            if(k==count-1)ms+=c.Effect==1?650:c.Effect==2?850:c.Effect==4?450:0;
            total+=Math.Max(20,ms);
            int rounded=(int)Math.Max(20,Math.Min(655350,Math.Round(total/10)*10-Duration));
            Steps.Add(new StepFrame{Index=index,Ms=rounded,At=Duration,Progress=(double)k/Math.Max(1,count-1)});
            Duration+=rounded;
        }
        Seek(c.Current);
    }
    public void Seek(int index)
    {
        if(Steps[Position].Index!=index)Position=Steps.FindIndex(s=>s.Index==index);
    }
    public StepFrame Now {get{return Steps[Position];}}
}