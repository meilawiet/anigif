using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class FloatingRecorder
{
    bool inSession,excluded;
    Action sessionAction,sessionEscape;

    [DllImport("user32.dll")]
    static extern bool SetWindowDisplayAffinity(IntPtr hwnd,uint affinity);

    public void StartSession(Rectangle editor)
    {
        if(!positioned)Reveal(editor);
        inSession=true;
        expanded=true;
        Manual.Enabled=Seconds.Enabled=Fps.Enabled=Open.Enabled=false;
        Record.Enabled=true;
        Arrange();
        Show();
        Update();
    }

    public void SetSessionAction(string title,string hint,Action click,Action escape)
    {
        sessionAction=click;
        sessionEscape=escape;
        Record.Text=title;
        secondsLabel.Text=hint;
        Record.Enabled=true;
    }

    public bool InvokeSessionAction()
    {
        if(!inSession)return false;
        if(sessionAction!=null)sessionAction();
        return true;
    }

    public void PrepareCapture()
    {
        compact=true;
        Manual.Visible=Seconds.Visible=Fps.Visible=fpsLabel.Visible=Open.Visible=false;
        secondsLabel.TextAlign=ContentAlignment.MiddleCenter;
        Arrange();
        excluded=SetWindowDisplayAffinity(Handle,0x11);

    }

    public void ShowElapsed(TimeSpan elapsed)
    {
        string time=elapsed.TotalHours>=1?elapsed.ToString(@"hh\:mm\:ss"):elapsed.ToString(@"mm\:ss");
        string label="录制中     "+time;
        if(secondsLabel.Text!=label)secondsLabel.Text=label;
    }

    public void EndSession()
    {
        if(excluded){SetWindowDisplayAffinity(Handle,0);excluded=false;}
        inSession=false;
        compact=false;
        Manual.Visible=Seconds.Visible=Fps.Visible=fpsLabel.Visible=Open.Visible=true;
        secondsLabel.TextAlign=ContentAlignment.MiddleLeft;
        sessionAction=sessionEscape=null;
        Record.Text="开始录制";
        Open.Enabled=Manual.Enabled=Fps.Enabled=true;
        Seconds.Enabled=!Manual.Checked;
        UpdateLabels();
    }
}