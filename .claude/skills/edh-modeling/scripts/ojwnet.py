#!/usr/bin/env python3
"""EDH with OpenJigWareNet (the cross-platform .NET 8 library): export and 3D view.  Windows, Linux, macOS.

Needs `pip install openjigware` (brings pythonnet; the .NET 8 runtime is fetched on the first run if it is missing).
Set OJW_DLL=<folder with OpenJigWare.dll> to use a newer library build than the one inside the package.

usage:
  python -X utf8 ojwnet.py doctor
  python -X utf8 ojwnet.py export <edh.txt> <stl_dir> <urdf_dir> [<view>] [<fixedBase 0|1>]
        Writes <urdf_dir>/robot_stl.urdf, robot_stl_isaac.urdf, robot_stl.xml (MJCF), robot_stl.usda, stl/ and
        <urdf_dir>/../export_log.txt : the same layout as MakeUrdfExport.exe, so check_edh.py can read it
        (pass this file to check_edh.py in place of the exe).  <view> is accepted for that reason only: this library
        exports every model as View = All (see references/openjigwarenet.md).
  python -X utf8 ojwnet.py view <edh.txt> [<stl_dir>] [--port 5100] [--mode stl|skeleton|both] [--no-browser] [--seconds N]
        Serves the 3D page (three.js) at http://localhost:<port>/makeurdf.html and opens the browser.
        Runs until Ctrl+C, or for N seconds with --seconds (use that when a program, not a person, starts it).
"""
import os
import re
import sys
import time
from pathlib import Path

for _s in (sys.stdout, sys.stderr):
    try:
        _s.reconfigure(encoding='utf-8')
    except Exception:
        pass


def load():
    try:
        import openjigware
        from openjigware import Ojw
    except ModuleNotFoundError:
        sys.exit('openjigware is not installed:  pip install openjigware')
    return openjigware, Ojw


def validate(text):
    """EDH validator of the library, or None when this library build has none."""
    try:
        from OpenJigWare import CEdhValidator
    except Exception:
        return None
    return [str(x) for x in CEdhValidator.Validate(text)]


def bridge(Ojw, edh_text, stl_dir=None, mode=None):
    b = Ojw.CWebBridge()
    b.AutoOpenViewer = False                     # export must not pop up a browser
    if stl_dir and os.path.isdir(stl_dir):
        b.SetAseAbsolutePath(os.path.abspath(stl_dir))      # the 3D page reads meshes from here
        b.AddStlSearchPath(os.path.abspath(stl_dir))
    if mode:
        b.SetViewMode(mode)
    return b, bool(b.LoadDhText(edh_text))


def cmd_doctor():
    pkg, Ojw = load()
    dll = Path(os.environ.get('OJW_DLL') or Path(pkg.__file__).parent / '_libs') / 'OpenJigWare.dll'
    print('openjigware', pkg.__version__, '| library', dll, '| exists', dll.exists())
    print('CWebBridge:', hasattr(Ojw, 'CWebBridge'), '| EDH validator:', validate('[0,0,0,0],[-1,0,1]') is not None)


def cmd_export(edh, stl_dir, urdf_dir, view='STL', fixed='1', *_):
    pkg, Ojw = load()
    out = Path(urdf_dir).resolve()
    out.mkdir(parents=True, exist_ok=True)
    log = ['[backend] OpenJigWareNet (openjigware %s): every model is exported as View = All' % pkg.__version__]
    text = Path(edh).read_text(encoding='utf-8-sig')
    warns = validate(text)
    if warns is None:
        log.append('[EDH 검증] 이 라이브러리 빌드에는 검증기가 없다 (문법 경고를 알 수 없음)')
    elif warns:
        log.append('[EDH 검증] 문법 경고 %d건 (Export 는 계속):' % len(warns))
        log += ['  ' + w for w in warns[:10]]
    else:
        log.append('[EDH 검증] 문법 경고 0건')
    b, ok = bridge(Ojw, text, stl_dir)
    log.append('[Load] LoadDhText -> %s' % ok)
    if ok:
        ok = bool(b.ExportUrdfFiles(str(out), 'robot_stl', fixed == '1'))
        log.append('[Export] ExportUrdfFiles -> %s' % ok)
    urdf = out / 'robot_stl.urdf'
    if urdf.exists():
        for name in sorted(set(re.findall(r'filename="([^"]+)"', urdf.read_text(encoding='utf-8')))):
            if not (out / name).exists():
                log.append('[Export] STL 없음(스킵): ' + name)
    (out.parent / 'export_log.txt').write_text('\r\n'.join(log) + '\r\n', encoding='utf-8')
    print('\n'.join(log))
    return 0 if ok else 1


def cmd_view(edh, *rest):
    opts = dict(port='5100', mode='both', seconds=None)
    pos, i, browser = [], 0, True
    while i < len(rest):
        if rest[i] == '--no-browser':
            browser = False
        elif rest[i].startswith('--') and rest[i][2:] in opts:
            opts[rest[i][2:]] = rest[i + 1]
            i += 1
        else:
            pos.append(rest[i])
        i += 1
    _, Ojw = load()
    b, ok = bridge(Ojw, Path(edh).read_text(encoding='utf-8-sig'), pos[0] if pos else None, opts['mode'])
    if not ok:
        sys.exit('LoadDhText failed: check the EDH')
    if not b.Start(int(opts['port']), browser):
        sys.exit('could not start the 3D page on port %s (in use?)' % opts['port'])
    print('3D view: http://localhost:%s/makeurdf.html   (Ctrl+C to stop)' % opts['port'], flush=True)
    try:
        end = time.time() + float(opts['seconds']) if opts['seconds'] else None
        while end is None or time.time() < end:
            time.sleep(0.2)
    except KeyboardInterrupt:
        pass
    finally:
        b.Stop()
    return 0


if __name__ == '__main__':
    cmds = dict(doctor=cmd_doctor, export=cmd_export, view=cmd_view)
    if len(sys.argv) < 2 or sys.argv[1] not in cmds:
        sys.exit(__doc__)
    sys.exit(cmds[sys.argv[1]](*sys.argv[2:]) or 0)
