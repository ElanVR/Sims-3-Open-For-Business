"""Real OS mouse clicks for the UI bench (run next to run_test_bench.py).

The bench logs `UI_BENCH_MOUSE; seq=N; x=X; y=Y; what=...` (TS3 client coordinates of a
control's centre). This helper watches the live OFBDebug export, and for each new request
brings the TS3 window to the front and left-clicks that point with SendInput, so the click
goes through TS3's own hit testing exactly as a player's would. Exits on UI_BENCH_REPORT,
when TS3 closes after having run, or after --minutes.
"""
import argparse, ctypes, ctypes.wintypes as wt, re, sys, time
from pathlib import Path

GAME = Path('D:/Sims 3 Saves/Los Sims 3')
REQ = re.compile(r'UI_BENCH_MOUSE; seq=(\d+); x=(-?\d+); y=(-?\d+); what=([^<;&]*)')
u = ctypes.windll.user32; k = ctypes.windll.kernel32
try: ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception: u.SetProcessDPIAware()

def ts3_window():
    best = []
    @ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)
    def cb(h, l):
        if not u.IsWindowVisible(h): return True
        pid = wt.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(pid))
        hp = k.OpenProcess(0x1000, False, pid.value)
        if hp:
            buf = ctypes.create_unicode_buffer(520); n = wt.DWORD(520)
            if k.QueryFullProcessImageNameW(hp, 0, buf, ctypes.byref(n)) and buf.value.lower().endswith(('ts3w.exe', 'ts3.exe')):
                r = wt.RECT(); u.GetClientRect(h, ctypes.byref(r)); best.append((r.right * r.bottom, h))
            k.CloseHandle(hp)
        return True
    u.EnumWindows(cb, 0)
    return max(best)[1] if best else None

class MI(ctypes.Structure):
    _fields_ = [('dx', ctypes.c_long), ('dy', ctypes.c_long), ('mouseData', wt.DWORD), ('dwFlags', wt.DWORD), ('time', wt.DWORD), ('dwExtraInfo', ctypes.c_size_t)]
class INPUT(ctypes.Structure):
    _fields_ = [('type', wt.DWORD), ('mi', MI)]

def send(flags):
    i = INPUT(0, MI(0, 0, 0, flags, 0, 0)); u.SendInput(1, ctypes.byref(i), ctypes.sizeof(i))

def focus(h):
    """Bring TS3 to the foreground for real. Windows refuses SetForegroundWindow from a background process
    (foreground lock): TS3 then shows hover tooltips but ignores the clicks (ui_tour 20261213_133955).
    Attaching to the foreground thread's input lifts the lock; a bare Alt tap is the documented fallback."""
    if u.GetForegroundWindow() == h: return True
    me = k.GetCurrentThreadId(); fg = u.GetWindowThreadProcessId(u.GetForegroundWindow(), None)
    attached = fg and fg != me and u.AttachThreadInput(me, fg, True)
    try: u.BringWindowToTop(h); u.SetForegroundWindow(h)
    finally:
        if attached: u.AttachThreadInput(me, fg, False)
    if u.GetForegroundWindow() != h:
        u.keybd_event(0x12, 0, 0, 0); u.keybd_event(0x12, 0, 2, 0); u.SetForegroundWindow(h)
    ok = u.GetForegroundWindow() == h
    if not ok: print('bench_mouse: TS3 could not take the foreground', flush=True)
    return ok

def click(h, x, y):
    p = wt.POINT(x, y); u.ClientToScreen(h, ctypes.byref(p))
    u.ShowWindow(h, 9); focus(h); time.sleep(0.3)
    # Approach in two moves so TS3 sees hover/enter before the press.
    u.SetCursorPos(p.x - 6, p.y - 4); time.sleep(0.25); u.SetCursorPos(p.x, p.y); time.sleep(0.35)
    send(0x0002); time.sleep(0.09); send(0x0004)  # LEFTDOWN, LEFTUP
    return p.x, p.y

def shot(path, x, y):
    """Screen ~1 s after the click, with the click point marked (red cross), for frame review."""
    try:
        from PIL import ImageGrab, ImageDraw
        time.sleep(1.0); im = ImageGrab.grab(); d = ImageDraw.Draw(im)
        d.line((x - 14, y, x + 14, y), fill=(255, 0, 0), width=3); d.line((x, y - 14, x, y + 14), fill=(255, 0, 0), width=3)
        im.convert('RGB').save(path, quality=88)
    except Exception as e: print('bench_mouse: screenshot failed', e, flush=True)

def main():
    ap = argparse.ArgumentParser(); ap.add_argument('--minutes', type=float, default=45)
    ap.add_argument('--shots', default=None, help='folder for a screenshot ~1 s after each click (click point marked)')
    ap.add_argument('--reports', type=int, default=1, help='stop after this many UI_BENCH_REPORT lines (one per scenario)')
    a = ap.parse_args()
    if a.shots: Path(a.shots).mkdir(parents=True, exist_ok=True)
    start = time.time(); done = set(); seen = {}; had_window = False; gone = None
    # Exports already present belong to earlier runs (a previous run's export can still be touched after this
    # helper starts and would end it at once on its UI_BENCH_REPORT): only read exports created from now on.
    old = {p.name for p in GAME.glob('OFBDebug_Export_*.xml')}
    print('bench_mouse: watching', GAME, flush=True)
    while time.time() - start < a.minutes * 60:
        h = ts3_window(); had_window |= bool(h)
        # A relaunch after a startup failure briefly has no window: only stop after 3 min without TS3.
        gone = None if h else (gone or time.time())
        if had_window and gone and time.time() - gone > 180: print('bench_mouse: TS3 closed', flush=True); return
        for p in GAME.glob('OFBDebug_Export_*.xml'):
            if p.name in old: continue
            try:
                st = p.stat()
                if st.st_mtime < start - 2: continue
                key = (st.st_mtime_ns, st.st_size)
                if seen.get(p.name) == key: continue
                seen[p.name] = key; text = p.read_text('utf8', 'replace')
            except OSError: continue
            for m in REQ.finditer(text):
                seq = int(m.group(1))
                if seq in done or not h: continue
                done.add(seq); sx, sy = click(h, int(m.group(2)), int(m.group(3)))
                print('bench_mouse: seq=%d what=%s client=(%s,%s) screen=(%d,%d)' % (seq, m.group(4), m.group(2), m.group(3), sx, sy), flush=True)
                if a.shots: shot(Path(a.shots) / ('%03d_%s.jpg' % (seq, m.group(4).strip())), sx, sy)
            if text.count('UI_BENCH_REPORT') >= a.reports: print('bench_mouse: report seen', flush=True); return
        time.sleep(0.5)

if __name__ == '__main__': main()
