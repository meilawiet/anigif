import ctypes as C
from ctypes import wintypes as W
import sys
import os, pathlib, shutil, subprocess, time, tkinter as tk
from PIL import Image

root = pathlib.Path(__file__).resolve().parents[1]
stage = root / "build-temp" / "phase2-check"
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
    def export(limit=False,shot=False,pack=True):
        before=set((stage/'exports').glob('*.gif'))
        click("导出作品")
        dial=wait(lambda:next((h for h in windows() if pid(h)==proc.pid and label(h)=='导出 GIF' and u.IsWindowVisible(h)),0))
        time.sleep(.2)
        def go(s):
            u.PostMessageW(wait(lambda:next((h for h in visible(dial) if label(h)==s and u.IsWindowEnabled(h)),0)),0xf5,0,0)
        if not pack:go('自动去重与局部压缩')
        if shot:
            go("试算大小")
            wait(lambda:any('试算结果' in label(h) for h in visible(dial)),5)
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
    press('复制帧');check('2 / 7')
    full=export(pack=False)
    opt=export(shot=True)
    assert full[1]==[80,80,100,120,140,160,180] and opt[1]==[160,100,120,140,160,180] and opt[-1]<full[-1]
    press('撤销')
    press('画面');press('局部循环')
    canvas_drag(90,35,265,146)
    portrait(main,'loop.png')
    press('完成框选')
    packed=export()
    with last_image() as im:
        inner=[]
        for i in range(6):
            im.seek(i)
            if i: assert im.tile[0][1][2]<300,im.tile
            im2=im.convert('RGB')
            assert im2.getpixel((305,163))==(40,92,168)
            inner.append(im2.getpixel((155,97)))
        assert len(set(inner))>=2
    plain=export(pack=False)
    assert packed[-1]<plain[-1] and packed[1]==plain[1]
    press('移除循环');press('特效');press('镜头')
    def change_number(h,val):
        put(h,str(val))
        u.SendMessageW(h,0x100,13,0)
        u.SendMessageW(h,0x101,13,0)
        time.sleep(.08)
    for h,n in zip(edits(main),[145,5,6]):change_number(h,n)
    choose(combos(main)[0],2)
    portrait(main,'lens.png')
    export()
    with last_image() as im:
        colors=list(im.convert('RGB').getdata())
        assert sum(r>183 and g>142 and b<123 for r,g,b in colors[:320*35])>60
    press('重置镜头');press('贴纸')
    def symbol():
        for retry in range(4):
            u.SendMessageW(button("添加贴纸"),0xf5,0,0)
            menu=next((h for h in windows() if pid(h)==proc.pid and h!=main and u.IsWindowVisible(h) and width(h)>65 and rect(h).bottom-rect(h).top>95),0)
            if menu:break
            time.sleep(.3)
        assert menu
        portrait(menu,'symbols.png')
        for msg in [0x200,0x201,0x202]:u.SendMessageW(menu,msg,int(msg==0x201),16*65536+40)
        wait(lambda:not u.IsWindowVisible(menu),3)
        button("移除")
    symbol()
    canvas_drag(160,100,260,50)
    portrait(main,'stickers.png')
    export()
    with last_image() as im:
        assert im.convert('RGB').getpixel((260,50))[0]>210
    press('撤销')
    export()
    with last_image() as im:
        assert im.convert('RGB').getpixel((160,100))[0]>210
    press('重做')
    press('下一帧')
    press('导入图片')
    pop=wait(lambda:next((h for h in windows() if pid(h)==proc.pid and label(h)=='添加图片贴纸' and u.IsWindowVisible(h)),0),5)
    time.sleep(.5)
    path=stage/'transparent.png'
    stamp=Image.new('RGBA',(60,60),(0,0,0,0))
    ImageDraw.Draw(stamp).rectangle((15,15,45,45),fill=(25,250,90,255))
    stamp.save(path)
    field=wait(lambda:next((h for h in visible(pop) if klass(h)=='edit'),0),4)
    put(field,str(path))
    u.PostMessageW(pop,0x111,1,0)
    wait(lambda:not u.IsWindowVisible(pop),4)
    wait(lambda:u.IsWindowEnabled(main) and any(u.SendMessageW(h,0x146,0,0)==2 for h in combos(main)),5)
    time.sleep(.4)
    canvas_drag(182,100,47,50)
    portrait(main,'layers.png')
    export()
    with last_image() as im:
        assert im.convert("RGB").getpixel((47,50))[1]<120
        im.seek(1)
        img=im.convert('RGB')
        assert img.getpixel((47,50))[1]>200 and img.getpixel((24,50))[0]>195
    u.MoveWindow(main,100,100,750,562,True)
    time.sleep(.25)
    portrait(main,'small.png')
    press('移除');press('移除');press('撤销');press('撤销')
    assert u.SendMessageW(combos(main)[0],0x146,0,0)==2
    press('重做');press('重做')
    press('剪辑');press('重置剪辑')
    for _ in range(67):
        u.SendMessageW(button('定格'),0xf5,0,0)
    check('34.28 秒')
    press('撤销');check('33.78 秒')
    u.PostMessageW(main,0x10,0,0)
    proc.wait(timeout=6)
    print("Phase 2 passed")
except:
    portrait(main,'failure.png')
    raise
finally:
    if proc.poll() is None:proc.terminate()
    proc.wait();surface.destroy()
