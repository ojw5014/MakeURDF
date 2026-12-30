"""Compile the headless OpenJigWare tools (MakeUrdfExport.exe, EdhToOjw.exe) next to a private copy of the MakeUrdf DLLs.

usage: python -X utf8 build_tools.py <MakeUrdf bin/Release folder> <out_dir>

The tools call the same OpenJigWare.dll code as the MakeUrdf window, so an EDH that passes here behaves the same in the
program.  They are 32-bit (.NET Framework 4, -platform:x86) like MakeUrdf.  The DLLs are copied so the tools keep working
when MakeUrdf is rebuilt; re-run this script to pick up a newer OpenJigWare.dll.  Prints the DLL build time: behaviour
(skeleton export, physics table) depends on it.

After compiling it exports a two-box probe robot and writes <out_dir>/traits.json, because two behaviours differ between
OpenJigWare builds and decide how an EDH must be written and exported:
  prismatic_jointrange  "mm"   = $jointrange on a sliding joint is millimetres (source from 2026-12-25 on)
                        "deg"  = the value is read as degrees, turned into radians and written as metres (builds up to 2026-12-13)
  skeleton_in_all_view  "visual_only" = with View = All the skeleton spheres/cylinders are drawn only (builds from 2026-12-09 on)
                        "body"        = they get collision and mass (older builds): export such a robot with View = STL only
make_edh.py and check_edh.py read this file.
"""
import glob
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
REFS = ['OpenJigWare.dll', 'Tao.Platform.Windows.dll', 'Tao.OpenGl.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll']


def dll_build_time(path):
    """Build time stamped inside the DLL (PE header).  The file time is useless after a git clone: it is the clone time."""
    try:
        head = Path(path).read_bytes()[:4096]
        pe = struct.unpack_from('<I', head, 0x3C)[0]
        t = struct.unpack_from('<I', head, pe + 8)[0]
        if not 946684800 < t < time.time() + 86400:      # not a real time stamp (deterministic build): fall back
            raise ValueError
    except Exception:
        t = os.path.getmtime(path)
    return time.strftime('%Y-%m-%d %H:%M', time.localtime(t))


def find_csc():
    for pat in (r'C:\Windows\Microsoft.NET\Framework64\v4.*\csc.exe', r'C:\Windows\Microsoft.NET\Framework\v4.*\csc.exe'):
        hits = sorted(glob.glob(pat))
        if hits:
            return hits[-1]
    raise SystemExit('csc.exe (.NET Framework 4) not found')


def main(release_dir, out_dir):
    rel, out = Path(release_dir).resolve(), Path(out_dir).resolve()      # csc runs with cwd=out: relative paths would double up
    if not (rel / 'OpenJigWare.dll').exists():
        raise SystemExit('OpenJigWare.dll not found in %s' % rel)
    out.mkdir(parents=True, exist_ok=True)
    for dll in rel.glob('*.dll'):
        shutil.copy2(dll, out / dll.name)
    csc = find_csc()
    for src in ('MakeUrdfExport.cs', 'EdhToOjw.cs'):
        exe = out / (Path(src).stem + '.exe')
        cmd = [csc, '-nologo', '-platform:x86', '-out:' + str(exe)] + ['-r:' + r for r in REFS] + [str(HERE / src)]
        r = subprocess.run(cmd, cwd=str(out), capture_output=True, text=True, encoding='utf-8', errors='replace')
        if r.returncode != 0 or not exe.exists():
            print(r.stdout[-3000:], r.stderr[-1000:])
            raise SystemExit('compile failed: ' + src)
        print('built', exe)
    traits = dict(dll_build_time=dll_build_time(out / 'OpenJigWare.dll'), **probe(out))
    (out / 'traits.json').write_text(json.dumps(traits, indent=1), encoding='utf-8')
    print('OpenJigWare.dll build time:', traits['dll_build_time'])
    print('traits:', json.dumps(traits))


PROBE = """[0,0,0,0],[-1,0,1]
@[#7,-1,1.0],[0,-1],[0,0,0],[0,0,0],[20,20,20,4,0]
[0,40,0,0],[-1,0,0]
[0,0,0,0],[1,2,0]
@[#7,-1,1.0],[1,1],[0,0,0],[0,0,0],[10,10,10,4,0]
$jointrange, T1, 0, 10
"""


def probe(out):
    """Export a two-box robot with one sliding joint limited to '0, 10' and look at what the DLL made of it."""
    res = dict(prismatic_jointrange='unknown', skeleton_in_all_view='unknown')
    work = out / '_probe'
    if work.exists():
        shutil.rmtree(work)
    (work / 'stl').mkdir(parents=True)
    (work / 'probe_edh.txt').write_text(PROBE.replace('\n', '\r\n'), encoding='utf-8', newline='')
    for view in ('STL', 'All'):
        try:
            subprocess.run([str(out / 'MakeUrdfExport.exe'), 'probe_edh.txt', 'stl', 'urdf_' + view, view, '1', '1', '0'],
                           cwd=str(work), capture_output=True, timeout=300)
            urdf = (work / ('urdf_' + view) / 'robot_stl.urdf').read_text(encoding='utf-8', errors='replace')
        except Exception as ex:                       # the probe is advice, never a reason to fail the build
            res['probe_error'] = repr(ex)
            return res
        if view == 'STL':
            m = re.search(r'<joint name="T1".*?<limit[^>]*upper="([-0-9.eE]+)"', urdf, re.S)
            if m:
                up = float(m.group(1))
                res['prismatic_jointrange'] = 'mm' if abs(up - 0.010) < 1e-4 else 'deg' if abs(up - 0.174533) < 1e-4 else 'unknown (upper=%g m)' % up
        else:
            col = re.findall(r'<collision>.*?</collision>', urdf, re.S)
            n = sum(1 for c in col if '<cylinder' in c)
            res['skeleton_in_all_view'] = 'body' if n else 'visual_only'
    return res


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
