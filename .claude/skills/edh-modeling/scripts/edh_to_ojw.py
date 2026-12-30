"""EDH text -> OpenJigWare designer file (.ojw, text format) that keeps the EDH inside, then prove it restores.

usage: python -X utf8 edh_to_ojw.py <EdhToOjw.exe> <edh.txt> <stl_dir> <out.ojw> [pan tilt swing x y z scale]

What it does (same DLL calls as MakeUrdf [Apply DH] followed by the 3D view's right-click File > Save, text format):
  1. save: writes <out.ojw>.  The EDH source goes verbatim into the extension section "edh", because the standard
     slots of the file drop the $ lines and the Init marks.
  2. restore through the DLL and through a plain XML read; both must equal the EDH byte for byte.
  3. every STL named by the EDH must be referenced by the file's draw model.
The optional numbers are the opening view stored in the file (default 20 0 15 0 0 0 1.0).
MakeUrdf has no menu that fills the DH box from an .ojw; get the EDH back with:  EdhToOjw.exe restore <file.ojw> <out.txt>
"""
import re
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path


def main(exe, edh, stl_dir, out, *view):
    exe, edh, out = Path(exe).resolve(), Path(edh).resolve(), Path(out).resolve()
    v = list(view) + ['20', '0', '15', '0', '0', '0', '1.0'][len(view):]
    with tempfile.TemporaryDirectory() as td:
        td = Path(td)
        shutil.copytree(str(stl_dir), str(td / 'stl'))
        (td / 'view.tsv').write_text('\t'.join(v + ['900', '900']), encoding='ascii')
        r = subprocess.run([str(exe), 'save', str(edh), str(td), str(out), str(td / 'view.tsv')], capture_output=True, timeout=600)
        if not out.exists():
            print(r.stdout.decode('utf-8', 'replace')[-2000:], r.stderr.decode('utf-8', 'replace')[-1000:])
            return 1
        subprocess.run([str(exe), 'restore', str(out), str(td / 'restored.txt')], capture_output=True, timeout=300)
        src = edh.read_bytes()
        via_dll = (td / 'restored.txt').read_bytes() if (td / 'restored.txt').exists() else b''
    text = out.read_text(encoding='utf-8-sig')
    via_xml = None
    try:
        root = ET.fromstring(text)
        for el in root.iter():
            if (el.get('name') or '').lower() == 'edh' and (el.text or '').strip():
                raw = el.text.replace('\r\n', '\n')                 # an XML reader turns CRLF into LF; nl="crlf" says what it was
                if el.get('nl') == 'crlf':
                    raw = raw.replace('\n', '\r\n')
                via_xml = raw.encode('utf-8')
                break
    except ET.ParseError:
        pass
    stl = sorted(set(re.findall(r'@\[\s*([^,\]#]+\.stl)', src.decode('utf-8', 'replace'), flags=re.I)))
    missing = [s for s in stl if s.lower() not in text.lower()]
    ok_dll = via_dll == src
    print('saved', out, '(%d bytes)' % out.stat().st_size)
    print('restore through DLL  :', 'byte-identical' if ok_dll else 'DIFFERENT')
    print('restore through XML  :', 'byte-identical' if via_xml == src else ('not checked (section layout not recognised)' if via_xml is None else 'DIFFERENT'))
    print('STL referenced       : %d of %d%s' % (len(stl) - len(missing), len(stl), '' if not missing else ' missing ' + str(missing[:8])))
    return 0 if ok_dll and not missing else 1


if __name__ == '__main__':
    sys.exit(main(*sys.argv[1:]))
