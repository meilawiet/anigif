import ctypes as C
from ctypes import wintypes as W
import sys
import os, pathlib, shutil, subprocess, time, tkinter as tk
from PIL import Image

root = pathlib.Path(__file__).resolve().parents[1]
stage = root / "build-temp" / "timeline-check"
stage.mkdir(parents=True, exist_ok=True)
exe = stage / "AniGif.exe"
shutil.copy2(root / exe.name, exe)
u = C.windll.user32
u.SetProcessDPIAware()
cb_type = C.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
def windows(parent=None):
    found = []
    cb = cb_type(lambda h, _: found.append(h) is None)
    if parent:
        u.EnumChildWindows(parent, cb, 0)
    else:
        u.EnumWindows(cb, 0)
    return found
def label(h):
    buf = C.create_unicode_buffer(256)
    u.GetWindowTextW(h, buf, len(buf))
    return buf.value
def pid(h):
    result = W.DWORD()
    u.GetWindowThreadProcessId(h, C.byref(result))
    return result.value
def wait(probe, timeout=12):
    end = time.monotonic() + timeout
    while time.monotonic() < end:
        surface.update()
        result = probe()
        if result: return result
        time.sleep(.02)
    raise RuntimeError("Timeout: " + str([(label(h),[label(k) for k in windows(h)]) for h in windows() if pid(h)==proc.pid and u.IsWindowVisible(h)]))
def rect(h):
    out = W.RECT()
    u.GetWindowRect(h,C.byref(out))
    return out
surface = tk.Tk()
surface.overrideredirect(True)
surface.geometry("280x180+50+60")
surface.attributes("-topmost", True)
panel=tk.Canvas(surface,bg="#e03030",highlightthickness=0)
panel.pack(fill="both",expand=True)
def blink():
    panel.configure(bg="#3050df" if panel.cget("bg")=="#e03030" else "#e03030")
    surface.after(330,blink)
blink()
surface.update()
proc = subprocess.Popen([str(exe)],cwd=stage)
try:
    main=wait(lambda: next((h for h in windows() if pid(h)==proc.pid and label(h)=="AniGif · 莓果手帐"),0))
    def button(name):
        return wait(lambda:next((h for h in windows(main) if label(h)==name and u.IsWindowEnabled(h) and u.IsWindowVisible(h)),0))
    def click(name): u.PostMessageW(button(name),0xf5,0,0)
    def portrait(h,name):
        box=rect(h)
        w,hgt=box.right-box.left,box.bottom-box.top
        g=C.windll.gdi32
        screen=u.GetDC(h)
        dc=g.CreateCompatibleDC(screen)
        bmp=g.CreateCompatibleBitmap(screen,w,hgt)
        old=g.SelectObject(dc,bmp)
        try:
            assert u.PrintWindow(h,dc,2)
            buf=C.create_string_buffer(w*hgt*4)
            assert g.GetBitmapBits(bmp,len(buf),buf)>0
            Image.frombytes("RGB",(w,hgt),buf.raw,"raw","BGRX").save(stage/name)
        finally:
            g.SelectObject(dc,old)
            g.DeleteObject(bmp)
            g.DeleteDC(dc)
            u.ReleaseDC(h,screen)
    time.sleep(.4)
    portrait(main,"berry-preview.png")
    def floatbar():
        return next((h for h in windows() if pid(h)==proc.pid and label(h)=="AniGif 悬浮录制" and u.IsWindowVisible(h)),0)
    def float_click(name):
        bar=wait(floatbar)
        target=wait(lambda:next((h for h in windows(bar) if label(h)==name and u.IsWindowEnabled(h)),0))
        u.PostMessageW(target,0xf5,0,0)
    def klass(h):
        buf=C.create_unicode_buffer(192)
        u.GetClassNameW(h,buf,len(buf))
        return buf.value.lower()
    floating = len(sys.argv)>1 and sys.argv[1]=="orb"
    if floating:
        u.PostMessageW(main,0x112,0xf020,0)
        orbwin=wait(floatbar)
        time.sleep(.25)
        assert abs((rect(orbwin).right-rect(orbwin).left)-(rect(orbwin).bottom-rect(orbwin).top))<3
        portrait(orbwin,"moon-orb.png")
        float_click("草莓悬浮球")
        wait(lambda:rect(orbwin).right-rect(orbwin).left>150)
        time.sleep(.3)
        portrait(orbwin,"moon-controls.png")
        float_click("编辑器")
        wait(lambda:not u.IsIconic(main) and not floatbar())
        u.PostMessageW(main,0x112,0xf020,0)
        float_click("草莓悬浮球")
        float_click("开始录制")
        canceled=wait(lambda:next((h for h in windows() if pid(h)==proc.pid and h!=main and u.IsWindowVisible(h) and rect(h).right-rect(h).left>=u.GetSystemMetrics(0)),0))
        assert floatbar()==orbwin
        u.PostMessageW(canceled,0x100,27,0)
        wait(lambda:not u.IsWindowVisible(canceled) and rect(orbwin).right-rect(orbwin).left<150)
        float_click("草莓悬浮球")
        wait(lambda:rect(orbwin).right-rect(orbwin).left>150)
        # Both slider controls fill the sheet width and have no child windows.
        wait(lambda:any(label(h)=="开始录制" and u.IsWindowVisible(h) for h in windows(orbwin)))
        time.sleep(.25)
        sliders=sorted([h for h in windows(orbwin) if u.IsWindowVisible(h) and not label(h) and not windows(h) and rect(h).right-rect(h).left>130],key=lambda h:rect(h).top)
        assert len(sliders)==2,[(klass(h),label(h)) for h in windows(orbwin)]
        for h,v,low,high in zip(sliders,(2,8),(1,2),(15,24)):
            w=rect(h).right-rect(h).left
            x=8+round((w-16)*(v-low)/(high-low))
            u.SendMessageW(h,0x201,1,(10<<16)|x)
            u.SendMessageW(h,0x202,0,(10<<16)|x)
        assert any("2 秒" in label(h) for h in windows(orbwin)) and any("8 FPS" in label(h) for h in windows(orbwin))
        float_click("手动结束")
        original_button=next(h for h in windows(orbwin) if label(h)=="开始录制")
        float_click("开始录制")
    else:
        click("录制设置")
        manual=wait(lambda:next((h for top in windows() if pid(top)==proc.pid and u.IsWindowVisible(top) for h in windows(top) if label(h)=="手动结束" and u.IsWindowVisible(h)),0))
        time.sleep(.3)
        portrait(u.GetAncestor(manual,2),"settings.png")
        u.SendMessageW(manual,0xf5,0,0)
        time.sleep(.2)
        portrait(u.GetAncestor(manual,2),"manual.png")
        u.PostMessageW(manual,0x100,27,0)
        time.sleep(.2)
        click("选区录制")
    overlay=wait(lambda: next((h for h in windows() if pid(h)==proc.pid and h!=main and u.IsWindowVisible(h) and rect(h).right-rect(h).left>=u.GetSystemMetrics(0)),0))
    session_window=wait(floatbar)
    assert not floating or session_window==orbwin
    x,y=surface.winfo_rootx()+15,surface.winfo_rooty()+15
    point=W.POINT(x,y)
    u.ScreenToClient(overlay,C.byref(point))
    def pos(dx,dy): return ((point.y+dy)<<16)|(point.x+dx)
    u.PostMessageW(overlay,0x201,1,pos(0,0))
    u.PostMessageW(overlay,0x200,1,pos(200,120))
    u.PostMessageW(overlay,0x202,0,pos(200,120))
    controls=session_window
    def control(name):
        return wait(lambda:next((h for h in windows(controls) if label(h)==name and u.IsWindowVisible(h)),0))
    finish=control("结束录制")
    assert not floating or finish==original_button
    length=3.0 if floating else 3.0
    start=time.monotonic()
    time.sleep(.18)
    portrait(controls,"berry-live.png")
    while time.monotonic()-start<length:
        assert floatbar()==controls and u.IsWindowVisible(finish) and u.IsWindowEnabled(finish)
        surface.update()
        time.sleep(.025)
    assert u.IsWindowVisible(finish) and list((stage/"capture-cache").glob("*.frames"))
    u.PostMessageW(finish,0xf5,0,0)
    wait(lambda:u.IsWindowVisible(main) and not u.IsIconic(main) and u.IsWindowEnabled(button("播放")),15)
    assert not floatbar()
    film=wait(lambda:next((h for h in windows(main) if rect(h).right-rect(h).left>800 and 42<=rect(h).bottom-rect(h).top<=75 and not windows(h) and u.IsWindowVisible(h)),0))
    width=rect(film).right-rect(film).left
    for x,y in [(3,width//4),(width-4,width*3//4)]:
        u.SendMessageW(film,0x201,1,(20<<16)|x)
        u.SendMessageW(film,0x200,1,(20<<16)|y)
        u.SendMessageW(film,0x202,0,(20<<16)|y)
    time.sleep(.15)
    assert any(label(h).startswith("第 ") and not label(h).startswith("第 1 /") for h in windows(main)),[label(h) for h in windows(main)]
    click("重置剪辑")
    wait(lambda:any(label(h).startswith("第 1 /") for h in windows(main)))
    click("下一帧")
    wait(lambda:any("第 2 / " in label(h) for h in windows(main)))
    click("上一帧")
    click("播放")
    click("暂停")
    def klass(h):
        buf=C.create_unicode_buffer(192)
        u.GetClassNameW(h,buf,len(buf))
        return buf.value.lower()
    time.sleep(.15)
    combos=[h for h in windows(main) if "combobox" in klass(h) and u.IsWindowVisible(h)]
    combo=max(combos,key=lambda h:rect(h).left)
    u.SendMessageW(combo,0x14e,5,0)
    u.SendMessageW(u.GetParent(combo),0x111,(1<<16)|(u.GetDlgCtrlID(combo)&65535),combo)
    time.sleep(.15)
    click("文字");button("新增");time.sleep(.12)
    editors=[h for h in windows(main) if ".edit." in klass(h) and u.IsWindowVisible(h)]
    subtitle=max(editors,key=lambda h:rect(h).right-rect(h).left)
    message=C.create_unicode_buffer("AniGif")
    u.SendMessageW(subtitle,0x0c,0,C.cast(message,C.c_void_p))
    time.sleep(.15)
    click("剪辑");button("重置剪辑");time.sleep(.2)
    portrait(main,"berry-edited.png")
    before=set((stage/"exports").glob("*.gif"))
    click("导出作品")
    dial=wait(lambda:next((h for h in windows() if pid(h)==proc.pid and label(h)=='导出 GIF' and u.IsWindowVisible(h)),0))
    u.PostMessageW(wait(lambda:next((h for h in windows(dial) if label(h)=='保存 GIF' and u.IsWindowVisible(h)),0)),0xf5,0,0)
    gif=wait(lambda:next(iter(set((stage/"exports").glob("*.gif"))-before),None))
    with Image.open(gif) as image:
        assert image.size==(200,120) and image.info["loop"]==0
        colors=set()
        duration=0
        for i in range(image.n_frames):
            image.seek(i)
            colors.add(image.convert("RGB").getpixel((30,30)))
            duration+=image.info["duration"]
        assert image.n_frames>=2 and abs(duration-length*500)<300,(image.n_frames,duration)
        assert any(r>b+100 for r,g,b in colors) and any(b>r+100 for r,g,b in colors),colors
        assert image.convert("RGB").getpixel((2,118)) != image.convert("RGB").getpixel((2,20))
        print("Verified edited capture, playback and export:",image.size,image.n_frames,duration,colors)
    u.PostMessageW(main,0x10,0,0)
    proc.wait(timeout=8)
    assert not list((stage/"capture-cache").glob("*.frames"))
finally:
    if proc.poll() is None: proc.terminate()
    proc.wait()
    surface.destroy()