"""Extract the built-in EDH examples from MakeUrdf Main.cs into text files.

usage: python -X utf8 extract_examples.py <path to MakeUrdf/Main.cs> <out_dir> [<Main.Designer.cs>]

MakeUrdf keeps its examples as C# string fields (m_strExample1 .. m_strExampleN, built from "..." + "..." pieces).
This reads the pieces in order, skips pieces on commented-out lines, and writes one ex<NN>_<name>.edh.txt per example
plus index.json (number, combo name, line counts, motor ids, $ directives used).  Re-run it when MakeUrdf gains examples.
"""
import json
import re
import sys
from pathlib import Path


def unescape(s):
    out, i = [], 0
    while i < len(s):
        c = s[i]
        if c == '\\' and i + 1 < len(s):
            n = s[i + 1]
            if n == 'u' and i + 5 < len(s):
                out.append(chr(int(s[i + 2:i + 6], 16))); i += 6; continue
            out.append({'r': '\r', 'n': '\n', 't': '\t', '"': '"', '\\': '\\', '0': '\0'}.get(n, n)); i += 2; continue
        out.append(c); i += 1
    return ''.join(out)


def literals(line):
    """String literals of one source line, ignoring anything after a // that is outside a literal."""
    res, i, n = [], 0, len(line)
    while i < n:
        if line.startswith('//', i):
            break
        if line[i] == '"':
            j = i + 1
            while j < n and line[j] != '"':
                j += 2 if line[j] == '\\' else 1
            res.append(unescape(line[i + 1:j])); i = j + 1; continue
        i += 1
    return res


def main(main_cs, out_dir, designer=None):
    src = Path(main_cs).read_text(encoding='utf-8-sig').splitlines()
    names = {}
    if designer and Path(designer).exists():
        d = Path(designer).read_text(encoding='utf-8-sig')
        m = re.search(r'cmbExample\.Items\.AddRange\(new object\[\] \{(.*?)\}\);', d, re.S)
        if m:
            for k, lit in enumerate(re.findall(r'"((?:[^"\\]|\\.)*)"', m.group(1))):
                names[k] = unescape(lit)
    out = Path(out_dir); out.mkdir(parents=True, exist_ok=True)
    index, i = [], 0
    while i < len(src):
        m = re.match(r'\s*private\s+string\s+m_strExample(\d+)\s*=(.*)$', src[i])
        if not m:
            i += 1; continue
        num, rest, parts = int(m.group(1)), m.group(2), []
        while True:
            parts += literals(rest)
            if re.search(r';\s*(//.*)?$', re.sub(r'"(?:[^"\\]|\\.)*"', '""', rest)) and not rest.strip().startswith('//'):
                break
            i += 1
            rest = src[i]
        text = ''.join(parts).replace('\r\n', '\n')
        combo = next((v for v in names.values() if re.match(r'%d\s*[:.]' % num, v)), None)
        first = next((l for l in text.split('\n') if l.strip().startswith('//')), '')
        slug = re.sub(r'[^A-Za-z0-9]+', '_', (combo or first)).strip('_').lower()[:40] or 'example'
        fn = 'ex%02d_%s.edh.txt' % (num, slug)
        (out / fn).write_text(text, encoding='utf-8', newline='\n')
        lines = [l.split('//')[0].strip() for l in text.split('\n')]
        motors = sorted({int(g) for l in lines if l.startswith('[') for g in re.findall(r'\],\s*\[\s*(\d+)\s*,', l)[:1]})
        index.append(dict(num=num, file=fn, combo=combo, first_comment=first.strip(), lines=len(lines),
                          stl_lines=sum(l.startswith('@') for l in lines), chains=sum(bool(re.match(r'\[[^\]]*\],\s*\[\s*-?\d+\s*,\s*\d+\s*,\s*1', l)) for l in lines),
                          motors=motors, directives=sorted({l.split(',')[0].strip() for l in lines if l.startswith('$')}),
                          has_bang='!' in lines, has_formula=any(',=;' in l or l.startswith('#') for l in lines)))
        i += 1
    index.sort(key=lambda d: d['num'])
    (out / 'index.json').write_text(json.dumps(index, indent=1, ensure_ascii=False), encoding='utf-8')
    for d in index:
        print('%2d %-44s lines %4d stl %3d chains %2d motors %s %s' % (d['num'], d['file'], d['lines'], d['stl_lines'], d['chains'],
              (str(d['motors'][:8]) + ('…' if len(d['motors']) > 8 else '')), ' '.join(d['directives'])))


if __name__ == '__main__':
    main(*sys.argv[1:4])
