"""Self test and worked example: a 6-joint box robot through make_edh.py and check_edh.py.

usage: python -X utf8 selftest.py <tools_dir with MakeUrdfExport.exe> <work_dir>

The robot is made of boxes so it needs no CAD: two chains from the base, joint axes -Y, +Z (sliding), -Z (wheel),
a slanted axis, -X (sliding) and -Z.  Look at <work_dir>/spec.json for a complete, small spec and at
<work_dir>/out/selftest_edh.txt for the EDH it turns into.  Prints PASS when the export matches the spec.
Run it after build_tools.py, and again whenever OpenJigWare.dll is replaced: it shows at once if the line convention,
the joint types or the limit handling changed.
"""
import json
import subprocess
import sys
from pathlib import Path

import trimesh

HERE = Path(__file__).resolve().parent


def box(folder, name, size, center):
    b = trimesh.creation.box(extents=size)
    b.apply_translation(center)
    b.export(str(folder / (name + '.stl')))


def main(tools, work):
    tools, work = Path(tools).resolve(), Path(work).resolve()
    (work / 'meshes').mkdir(parents=True, exist_ok=True)
    m = work / 'meshes'
    box(m, 'base', (80, 80, 20), (0, 0, 10))
    box(m, 'a1', (20, 20, 60), (0, 30, 50))
    box(m, 'a2', (15, 15, 50), (0, 30, 105))
    box(m, 'a3', (30, 30, 8), (0, 30, 134))
    box(m, 'b1', (20, 60, 20), (0, -60, 30))
    box(m, 'b2', (40, 15, 15), (-30, -90, 30))
    box(m, 'b3', (10, 10, 40), (-50, -90, 50))
    spec = dict(
        name='selftest', prefix='st_', comment=['edh-modeling self test: box robot'], mesh_dir='meshes', base_link='base',
        default_density=1.24,
        joints=[dict(name='J1', id=1, parent='base', child='A1', origin=[0, 30, 20], axis='-Y', limits=[-90, 45]),
                dict(name='J2', id=2, parent='A1', child='A2', origin=[0, 30, 80], axis='+Z', type='prismatic', limits=[0, 30]),
                dict(name='J3', id=3, parent='A2', child='A3', origin=[0, 30, 130], axis='-Z', type='continuous'),
                dict(name='J4', id=4, parent='base', child='B1', origin=[0, -30, 30], axis=[1, 1, 0], limits=[-60, 60]),
                dict(name='J5', id=5, parent='B1', child='B2', origin=[0, -90, 30], axis='-X', type='prismatic', limits=[-10, 25]),
                dict(name='J6', id=6, parent='B2', child='B3', origin=[-50, -90, 30], axis='-Z', limits=[-120, 30])],
        chains=[dict(name='A', joints=['J1', 'J2', 'J3'], tcp=[0, 0, 8]), dict(name='B', joints=['J4', 'J5', 'J6'], tcp=[0, 0, 40])],
        parts={'base': dict(link='base', file='base.stl'), 'a1': dict(link='A1', file='a1.stl'),
               'a2': dict(link='A2', file='a2.stl', mass_g=30), 'a3': dict(link='A3', file='a3.stl'),
               'b1': dict(link='B1', file='b1.stl'), 'b2': dict(link='B2', file='b2.stl', density=2.7),
               'b3': dict(link='B3', file='b3.stl')})
    (work / 'spec.json').write_text(json.dumps(spec, indent=1), encoding='utf-8')
    py = [sys.executable, '-X', 'utf8']
    r = subprocess.run(py + [str(HERE / 'make_edh.py'), str(work / 'spec.json'), str(work / 'out'), str(tools)], capture_output=True)
    if r.returncode != 0:
        print(r.stderr.decode('utf-8', 'replace')[-2000:]); print('FAIL (make_edh)'); return 1
    r = subprocess.run(py + [str(HERE / 'check_edh.py'), str(tools / 'MakeUrdfExport.exe'), str(work / 'out' / 'selftest_edh.txt'),
                             str(work / 'out' / 'stl'), str(work / 'chk'), '--parts', str(work / 'out' / 'edh_parts.json')],
                       capture_output=True)
    rep = work / 'chk' / 'check_report.json'
    if not rep.exists():
        print(r.stdout.decode('utf-8', 'replace')[-2000:], r.stderr.decode('utf-8', 'replace')[-1000:]); print('FAIL (no report)'); return 1
    d = json.loads(rep.read_text(encoding='utf-8'))
    for e in d['joints']:
        print(e['name'], e['type'], 'origin', e['origin_mm'], 'axis', e['axis'], 'limits', e.get('limits'))
    print('geometry', d['geometry'], '| total', d['mass']['total_g'], 'g')
    print('problems', d['problems'])
    print('PASS' if d['pass'] else 'FAIL')
    return 0 if d['pass'] else 1


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
