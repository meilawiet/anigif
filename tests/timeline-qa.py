import ctypes as C
from ctypes import wintypes as W
import sys
import os, pathlib, shutil, subprocess, time, tkinter as tk
from PIL import Image

root = pathlib.Path(__file__).resolve().parents[1]
stage = root / "build-temp" / "range-check"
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
from PIL import ImageDraw
images=[]
for i in range(6):
    img=Image.new("RGB",(320,200),(40+35*i,92,168))
    d=ImageDraw.Draw(img)
    d.rectangle((0,0,88,200),fill=(220,60,50))
    d.ellipse((95+i*19,60,150+i*19,115),fill=(246,189,64))
    images.append(img)
source=stage/'test-6.gif'
images[0].save(source,save_all=True,append_images=images[1:],duration=[80,100,120,140,160,180],loop=0,disposal=1)
proc = subprocess.Popen([str(exe),str(source)],cwd=stage)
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
    def visible(parent):
        return [h for h in windows(parent) if u.IsWindowVisible(h)]
    def choose(h,index):
        u.SendMessageW(h,0x14e,index,0)
        u.SendMessageW(u.GetParent(h),0x111,(1<<16)|(u.GetDlgCtrlID(h)&65535),h)
        time.sleep(.12)
    def combos(parent):
        return sorted([h for h in visible(parent) if "combobox" in klass(h)],key=lambda h:(rect(h).top,rect(h).left))
    def width(h):return rect(h).right-rect(h).left
    def edits(parent):return sorted([h for h in visible(parent) if ".edit." in klass(h)],key=lambda h:(rect(h).top,rect(h).left))
    def put(h,s):
        message=C.create_unicode_buffer(s)
        u.SendMessageW(h,0x0c,0,C.cast(message,C.c_void_p))
        time.sleep(.1)
    def state():
        return next((label(h) for h in visible(main) if label(h).startswith('第 ')),'')
    def check(s):
        wait(lambda:s in state(),3)
    def press(name):
        click(name)
        time.sleep(.18)
    def export(limit=False,shot=False):
        before=set((stage/'exports').glob('*.gif'))
        click("导出作品")
        dial=wait(lambda:next((h for h in windows() if pid(h)==proc.pid and label(h)=='导出 GIF' and u.IsWindowVisible(h)),0))
        time.sleep(.2)
        def go(s):
            u.PostMessageW(wait(lambda:next((h for h in visible(dial) if label(h)==s and u.IsWindowEnabled(h)),0)),0xf5,0,0)
        if limit:
            put(edits(dial)[0],'200')
            choose(combos(dial)[0],1)
            put(edits(dial)[1],'7')
            go('试算大小')
            wait(lambda:any('试算结果' in label(h) for h in visible(dial)),5)
            print('estimate', [label(h) for h in visible(dial) if label(h)])
        if shot:portrait(dial,"save-options.png")
        go('保存 GIF')
        result=wait(lambda:next(iter(set((stage/'exports').glob('*.gif'))-before),None),5)
        wait(lambda:not u.IsWindowVisible(dial))
        with Image.open(result) as pic:
            delays=[];colors=[]
            for i in range(pic.n_frames):
                pic.seek(i)
                delays.append(pic.info['duration'])
                colors.append(pic.convert('RGB').getpixel((pic.width-3,5)))
            print(result.name,result.stat().st_size,pic.size,delays,colors[:2],flush=True)
            return pic.size,delays,colors,result.stat().st_size
    def canvas_drag(x,y,x1,y1):
        pane=max([h for h in visible(main) if not windows(h)],key=lambda h:width(h)*(rect(h).bottom-rect(h).top))
        a=rect(pane)
        k=min(width(pane)/320,(a.bottom-a.top)/200)
        def pos(px,py):
            return round(width(pane)/2+(px-160)*k)+(round((a.bottom-a.top)/2+(py-100)*k)<<16)
        u.SendMessageW(pane,0x201,1,pos(x,y))
        u.SendMessageW(pane,0x200,1,pos(x1,y1))
        u.SendMessageW(pane,0x202,0,pos(x1,y1))
        time.sleep(.2)
    def last_image():
        return Image.open(max((stage/'exports').glob('*.gif'),key=lambda p:p.stat().st_mtime_ns))
    check('1 / 6')
    def select(a,b):
        film=next(h for h in visible(main) if width(h)>650 and 42<=rect(h).bottom-rect(h).top<=75 and not windows(h))
        w=width(film)
        for x,y in [(3,round(w*(a-1)/6)),(w-4,round(w*b/6))]:
            u.SendMessageW(film,0x201,1,(20<<16)|x)
            u.SendMessageW(film,0x200,1,(20<<16)|y)
            u.SendMessageW(film,0x202,0,(20<<16)|y)
        time.sleep(.18)
        assert any(label(h)=='选中 '+str(b-a+1)+' 帧' for h in visible(main)),state()
    select(2,4)
    portrait(main,'select.png')
    press('仅保留选段');check('1 / 3')
    assert not any(label(h)=='删除选段' for h in visible(main))
    portrait(main,'kept.png')
    _,ds,cs,_=export()
    assert ds==[100,120,140] and [a[0] for a in cs]==[75,110,145]
    press('撤销');check('4 / 6')
    press('删除选段');check('2 / 3')
    portrait(main,'join.png')
    _,ds,cs,_=export()
    assert ds==[80,160,180] and [a[0] for a in cs]==[40,180,215]
    press('撤销');press('重做');check('2 / 3')
    press('重置剪辑');check('1 / 6')
    press('下一帧');press('定格')
    press('文字');put(max(edits(main),key=width),'测试')
    choose(combos(main)[1],1)
    def set_field(h,v):
        put(h,str(v))
        u.SendMessageW(h,0x100,13,0)
        u.SendMessageW(h,0x101,13,0)
        time.sleep(.12)
    set_field(edits(main)[-2],3)
    set_field(edits(main)[-1],5)
    press('剪辑')
    select(2,4)
    u.MoveWindow(main,60,80,750,562,True)
    time.sleep(.2)
    portrait(main,'compact.png')
    press('仅保留选段');check('1 / 3')
    size,ds,cs,n=export()
    assert ds==[600,120,140],ds
    with last_image() as im:
        counts=[]
        for k in range(3):
            im.seek(k)
            counts.append(sum(1 for c in im.convert("RGB").getdata() if min(c)>220))
        assert counts[0]==0 and min(counts[1:])>1,counts
    press('重置剪辑');select(6,6)
    press('仅保留选段');check('1 / 1')
    assert export()[1]==[180]
    press('撤销');press('删除选段');check("5 / 5")
    press('重置剪辑');select(1,1);press("删除选段");check("1 / 5")
    assert export()[1]==[100,120,140,160,180]
    press("录制设置")
    def settings():
        return next((h for h in windows() if pid(h)==proc.pid and h!=main and u.IsWindowVisible(h) and any(label(k)=='定时录制' for k in visible(h))),0)
    dialog=wait(settings)
    time.sleep(.3)
    rails=sorted([h for h in visible(dialog) if not windows(h) and width(h)>110 and not label(h)],key=lambda h:rect(h).top)
    assert len(rails)==2,rails
    for rail,x in zip(rails,[8,width(rails[1])-8]):
        u.SendMessageW(rail,0x201,1,(10<<16)|x)
        u.SendMessageW(rail,0x202,0,(10<<16)|x)
    wait(lambda:any('1 秒' in label(h) and '24 FPS' in label(h) for h in visible(main)),3)
    set_field(edits(dialog)[1],15)
    wait(lambda:any('15 FPS' in label(h) for h in visible(main)),3)
    print("range and settings passed",flush=True)
except:
    portrait(main,'failed.png');raise
finally:
    proc.terminate();proc.wait();surface.destroy()