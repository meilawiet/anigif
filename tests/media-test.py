import ctypes as C
from ctypes import wintypes as W
import sys
import os, pathlib, shutil, subprocess, time, tkinter as tk
from PIL import Image

root = pathlib.Path(__file__).resolve().parents[1]
stage = root / "build-temp" / "media-check"
stage.mkdir(parents=True, exist_ok=True)
exe = stage / "AniGif.exe"
shutil.copy2(root / exe.name,exe)
tool=stage/'tools'/'ffmpeg'/'ffmpeg.exe'
tool.parent.mkdir(exist_ok=True,parents=True)
if not tool.exists():os.link(root/'tools'/'ffmpeg'/'ffmpeg.exe',tool)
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
scenario=sys.argv[1]
inputs=[source]
if scenario == 'video':
    demo = stage / 'demo.mp4'
    subprocess.run([str(tool), '-nostdin', '-loglevel', 'error', '-y', '-f', 'lavfi',
                    '-i', 'testsrc2=size=320x180:rate=12:duration=3', '-c:v', 'libx264', str(demo)], check=True)
    inputs = [demo]
if scenario=='photos':
    inputs=[]
    for i,n in [(2,10),(0,1),(1,2)]:
        fn=stage/('photo'+str(n)+'.png')
        images[i].save(fn);inputs.append(fn)
proc = subprocess.Popen([str(exe)]+list(map(str,inputs)),cwd=stage)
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
    def dialog(title):
        return wait(lambda:next((h for h in windows() if pid(h)==proc.pid and label(h)==title and u.IsWindowVisible(h)),0),6)
    def action(dial,title):
        tgt=wait(lambda:next((h for h in visible(dial) if label(h)==title and u.IsWindowEnabled(h)),0),8)
        u.PostMessageW(tgt,0xf5,0,0)
        time.sleep(.25)
    def number(h,v):
        put(h,str(v));u.SendMessageW(h,0x100,13,0);u.SendMessageW(h,0x101,13,0)
    if scenario!='gif':
        dial=dialog("截取视频" if scenario=="video" else "图片合成")
        wait(lambda:any(label(h)=="导入片段" and u.IsWindowEnabled(h) for h in visible(dial)),9)
        if scenario=='video':
            number(edits(dial)[0],1)
            number(edits(dial)[1],1.5)
            action(dial,'预览起点')
            time.sleep(.45)
        portrait(dial,scenario+'.png')
        action(dial,'导入片段')
        check('1 / 18' if scenario=='video' else '1 / 3')
        print('import',state(),flush=True)
        portrait(main,scenario+'-loaded.png')
        sz,ds,cs,n=export()
        if scenario=='video':assert len(ds)==18 and sum(ds)==1500 and sz==(320,180)
        else:assert [c[0] for c in cs]==[40,75,110]
    else:
        check('1 / 6')
        press("画面");press("右转 90°");check("200 × 320")
        choose(combos(main)[1],1)
        portrait(main,'rotation.png')
        sz,ds,cs,n=export()
        assert sz==(200,320) and all(max(c)-min(c)<3 for c in cs)
        press('恢复画面');check("320 × 200")
        press("剪辑")
        for _ in range(5):press('下一帧')
        press('定格');check('1.28 秒')
        before=set((stage/'exports').glob('*.gif'))
        click("导出作品");dial=dialog("导出 GIF")
        action(dial,"MP4");action(dial,"GIF")
        choose(combos(dial)[0],4)
        portrait(dial,'global.png')
        action(dial,'保存 GIF')
        f=wait(lambda:next(iter(set((stage/'exports').glob('*.gif'))-before),None),6)
        with Image.open(f) as im:
            ds=[]
            for i in range(im.n_frames):
                im.seek(i);ds.append(im.info['duration'])
            print("palette",ds,flush=True)
            assert ds==[80,100,120,140,160,680]
        for fmt in ['WebP','APNG','MP4','PNG']:
            ext=fmt.lower()
            before=set((stage/'exports').glob('*.'+ext))
            click("导出作品")
            dial=dialog('导出 GIF')
            action(dial,fmt)
            portrait(dial,ext+'-dialog.png')
            action(dial,'保存 '+fmt)
            f=wait(lambda:next(iter(set((stage/'exports').glob('*.'+ext))-before),None),8)
            print(fmt,f.stat().st_size,flush=True)
            if fmt=='MP4':
                import re
                info=subprocess.run([str(tool),'-i',str(f),'-f','null','-'],stderr=subprocess.PIPE,creationflags=0x8000000).stderr.decode('utf8','ignore')
                print(re.findall(r'Duration: .*',info),flush=True)
                assert 'Duration: 00:00:01.28' in info
            else:
                with Image.open(f) as im:
                    assert im.size==(320,200)
                    if fmt=='PNG':assert im.convert('RGB').getpixel((310,10))[0]==215
                    else:
                        ds=[]
                        for i in range(im.n_frames):
                            im.seek(i);im.load();ds.append(round(im.info['duration']))
                        print(ds,flush=True)
                        assert ds==[80,100,120,140,160,680]
    print('PASS',scenario)
finally:
    if proc.poll() is None:proc.terminate()
    proc.wait();surface.destroy()