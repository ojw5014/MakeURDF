"""Export an EDH with the real OpenJigWare code (headless MakeUrdf [View URDF]) and check what came out.

usage: python -X utf8 check_edh.py <MakeUrdfExport.exe | ojwnet.py> <edh.txt> <stl_dir> <work_dir>
                                   [--parts edh_parts.json] [--view STL|All|Skeleton] [--free-base] [--render <png prefix>]

  MakeUrdfExport.exe  built by build_tools.py
  ojwnet.py           instead of the exe: export with OpenJigWareNet (pip install openjigware; Windows, Linux, macOS)
  stl_dir             folder that holds the STL files the EDH names
  work_dir            emptied and refilled: urdf/robot_stl.urdf, robot_stl_isaac.urdf, robot_stl.xml (MJCF), urdf/stl/,
                      export_log.txt, check_report.json
  --parts             edh_parts.json written by make_edh.py: adds the comparison against the intended robot
  --view              what the MakeUrdf View box would be set to (default STL)

Always reported (check_report.json, summary on stdout):
  validator warnings, physics log, missing STL files, geometry counts (mesh / sphere / cylinder / box) of visual and
  collision, joints (type, world origin and axis at the zero pose, limits, effort, velocity, mimic), link masses.
With --parts, additionally:
  every STL sits on its assembly coordinates at the zero pose, each joint T<id> has the intended origin / axis / limits and
  carries the intended parts, forward kinematics matches the product of exponentials of the joint table at random poses,
  link masses match the targets.
Exit code 0 = no problem found, 1 = problems (listed under "problems").
"notes" lists things that are legal but usually a mistake (mimic joints from a repeated motor number, joints left at the
default limits, how this build reads sliding-joint limits, a free root joint in the MJCF): read them every time.
"""
import argparse
import json
import math
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

import numpy as np

# servo body mass (g) the OpenJigWare table assigns to the mesh named in a $servo line
SERVO_G = {'XL330-M077': 18, 'XL330-M288': 18, 'XC330-M181': 23, 'XC330-M288': 23, 'XC330-T181': 23, 'XC330-T288': 23,
           'XL430-W250': 56, '2XL430-W250': 100, 'XM430-W210': 82, 'XM430-W350': 82, 'XC430-W150': 63, 'XC430-W240': 63}


def rpy(r, p, y):
    cr, sr, cp, sp, cy, sy = math.cos(r), math.sin(r), math.cos(p), math.sin(p), math.cos(y), math.sin(y)
    return (np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]])
            @ np.array([[1, 0, 0], [0, cr, -sr], [0, sr, cr]]))


def origin(el):
    T = np.eye(4)
    o = el.find('origin') if el is not None else None
    if o is not None:
        T[:3, :3] = rpy(*[float(v) for v in o.get('rpy', '0 0 0').split()])
        T[:3, 3] = [float(v) * 1000.0 for v in o.get('xyz', '0 0 0').split()]          # mm
    return T


def rot(axis, ang):
    a = np.asarray(axis, float)
    a = a / np.linalg.norm(a)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + math.sin(ang) * K + (1 - math.cos(ang)) * K @ K


def motion(jtype, axis, point, q):
    """World transform of 'joint value q' for an axis through point (revolute: rad, prismatic: mm)."""
    T = np.eye(4)
    if jtype == 'prismatic':
        T[:3, 3] = np.asarray(axis, float) * q
    else:
        R = rot(axis, q)
        T[:3, :3] = R
        T[:3, 3] = np.asarray(point) - R @ np.asarray(point)
    return T


class Urdf:
    def __init__(self, path):
        self.root = ET.parse(path).getroot()
        self.joints = {j.get('name'): j for j in self.root.findall('joint')}
        self.by_child = {j.find('child').get('link'): j for j in self.root.findall('joint')}
        self.links = {l.get('name'): l for l in self.root.findall('link')}

    def T(self, link, q):
        j = self.by_child.get(link)
        if j is None:
            return np.eye(4)
        T = self.T(j.find('parent').get('link'), q) @ origin(j)
        v = q.get(j.get('name'), 0.0)
        if j.get('type') in ('revolute', 'continuous', 'prismatic') and v:
            ax = [float(s) for s in j.find('axis').get('xyz').split()]
            M = np.eye(4)
            if j.get('type') == 'prismatic':
                M[:3, 3] = np.array(ax) * v
            else:
                M[:3, :3] = rot(ax, v)
            T = T @ M
        return T

    def meshes(self, link, tag='visual'):
        out = []
        for v in self.links[link].findall(tag):
            m = v.find('geometry/mesh')
            if m is not None:
                out.append((Path(m.get('filename')).name, origin(v), [float(s) for s in m.get('scale', '1 1 1').split()]))
        return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('exe'); ap.add_argument('edh'); ap.add_argument('stl_dir'); ap.add_argument('work')
    ap.add_argument('--parts'); ap.add_argument('--view', default='STL', choices=['STL', 'All', 'Skeleton'])
    ap.add_argument('--free-base', action='store_true'); ap.add_argument('--render')
    a = ap.parse_args()
    work = Path(a.work).resolve()
    if work.exists():
        shutil.rmtree(work)
    work.mkdir(parents=True)
    res, problems, notes = {}, [], []
    try:
        exe = [str(Path(a.exe).resolve())]
        if a.exe.lower().endswith('.py'):           # ojwnet.py: the cross-platform OpenJigWareNet exporter
            exe = [sys.executable, '-X', 'utf8'] + exe + ['export']
        subprocess.run(exe + [str(Path(a.edh).resolve()), str(Path(a.stl_dir).resolve()), 'urdf',
                              a.view, '0' if a.free_base else '1', '1', '1'], cwd=str(work), capture_output=True, timeout=900)
    except subprocess.TimeoutExpired:
        problems.append('exporter did not finish in 900 s')
    logf = work / 'export_log.txt'
    log = logf.read_text(encoding='utf-8-sig').splitlines() if logf.exists() else []
    res['export_log'] = [l for l in log if 'STL 복사' not in l]
    urdf = work / 'urdf' / 'robot_stl.urdf'
    if not urdf.exists():
        problems.append('no robot_stl.urdf was written (see export_log)')
        res['problems'] = problems
        (work / 'check_report.json').write_text(json.dumps(res, indent=1, ensure_ascii=False), encoding='utf-8')
        print(json.dumps(res, indent=1, ensure_ascii=False))
        return 1
    if not any('문법 경고 0건' in l for l in log):
        problems.append('EDH validator warnings: ' + ' | '.join(l.strip() for l in log if '라인' in l or '문법 경고' in l))
    for l in log:
        if 'STL 없음' in l:
            problems.append(l.strip())
        if '[Physics] 경고' in l or '자동 기입 실패' in l:
            problems.append(l.strip())
    U = Urdf(urdf)
    # ---- geometry counts: skeleton shapes in collision are the classic contamination
    geo = {}
    for ln, l in U.links.items():
        for tag in ('visual', 'collision'):
            for v in l.findall(tag):
                g = v.find('geometry')
                k = tag + ':' + (list(g)[0].tag if g is not None and len(g) else 'none')
                geo[k] = geo.get(k, 0) + 1
    res['geometry'] = geo
    meshed = {ln for ln in U.links if U.meshes(ln)}
    meshless = [ln for ln in U.links if ln not in meshed and ln != 'world']
    prim_col = sum(v for k, v in geo.items() if k.startswith('collision:') and k != 'collision:mesh')
    if meshed and prim_col > len(meshless):
        problems.append('%d primitive collision shapes but only %d links without a mesh: skeleton shapes went into the model '
                        '(export with View = STL or update OpenJigWare.dll)' % (prim_col, len(meshless)))
    # ---- joints
    jl = []
    for jn, j in U.joints.items():
        if j.get('type') == 'fixed':
            continue
        child = j.find('child').get('link')
        Tc = U.T(child, {})
        axw = Tc[:3, :3] @ np.array([float(s) for s in j.find('axis').get('xyz').split()])
        lim, mim = j.find('limit'), j.find('mimic')
        k = 1.0 if j.get('type') == 'prismatic' else 180.0 / math.pi
        e = dict(name=jn, type=j.get('type'), child=child, origin_mm=[round(float(v), 4) for v in Tc[:3, 3]],
                 axis=[round(float(v), 6) for v in axw])
        if lim is not None:
            if lim.get('lower') is not None:
                e['limits'] = [round(float(lim.get('lower')) * (1000.0 if k == 1.0 else k), 3), round(float(lim.get('upper')) * (1000.0 if k == 1.0 else k), 3)]
            e['effort'], e['velocity'] = float(lim.get('effort', 0)), float(lim.get('velocity', 0))
        if mim is not None:
            e['mimic'] = '%s x %s' % (mim.get('joint'), mim.get('multiplier', '1'))
        jl.append(e)
    res['joints'] = jl
    # ---- things that are legal but usually a mistake: said as notes, the reader decides
    tf = Path(a.exe).resolve().parent / 'traits.json'
    traits = json.loads(tf.read_text(encoding='utf-8')) if tf.exists() else {}
    res['openjigware_build'] = traits
    for e in jl:
        L = e.get('limits')
        if 'mimic' in e:
            notes.append('%s is a mimic joint (%s): the motor number is used more than once. Intended (gripper, parallel link) or a repeated number by mistake?' % (e['name'], e['mimic']))
        elif e['type'] == 'revolute' and L and abs(L[0] + 180) < 1e-3 and abs(L[1] - 180) < 1e-3:
            notes.append('%s has the default limits -180..180 deg: no $jointrange reached it (missing line, or a misspelled directive / wrong axis id, which is ignored without a warning)' % e['name'])
        elif e['type'] == 'prismatic' and L and abs(L[0] + 3141.593) < 0.01 and abs(L[1] - 3141.593) < 0.01:
            notes.append('%s (sliding) has the default limits -3141.6..3141.6 mm: no $jointrange reached it' % e['name'])
        elif e['type'] == 'prismatic' and L and traits.get('prismatic_jointrange') == 'deg':
            notes.append('%s (sliding) limits %s mm. This OpenJigWare build reads $jointrange on a sliding joint as degrees -> radians -> metres, '
                         'so the EDH line must hold degrees(mm/1000); a line written in mm gives 17.45 mm per unit. Builds made from the '
                         '2026-12-25 source read mm instead.' % (e['name'], L))
        elif e['type'] == 'prismatic' and L and traits.get('prismatic_jointrange') == 'mm':
            notes.append('%s (sliding) limits %s mm. This OpenJigWare build reads $jointrange on a sliding joint as mm (older builds read degrees).' % (e['name'], L))
    for l in log:
        if 'EDH 지시자' in l:
            notes.append('directives applied (compare with the number of lines you wrote): ' + l.split(']', 1)[-1].strip())
    mass = {ln: float(l.find('inertial/mass').get('value')) * 1000.0 for ln, l in U.links.items() if l.find('inertial') is not None}
    res['mass'] = dict(total_g=round(sum(mass.values()), 3), meshless_links_g=round(sum(mass[l] for l in meshless if l in mass), 4),
                       per_urdf_link_g={k: round(v, 3) for k, v in mass.items()})
    res['links'] = dict(total=len(U.links), with_mesh=len(meshed), without_mesh=meshless)

    # ---- comparison with the intended robot
    if a.parts:
        META = json.loads(Path(a.parts).read_text(encoding='utf-8'))
        worst, file_link = 0.0, {}
        for ln in U.links:
            TL = U.T(ln, {})
            for fn, TV, sc in U.meshes(ln):
                M = TL @ TV
                M[:3, :3] = M[:3, :3] * (np.array(sc) * 1000.0)                       # mesh mm -> m -> mm
                worst = max(worst, float(np.abs(M - np.eye(4)).max()))
                file_link[fn] = ln
        want_files = {d['file'] for d in META['parts'].values()}
        res['zero_pose'] = dict(mesh_files=len(file_link), expected=len(want_files), max_matrix_deviation=worst)
        if set(file_link) != want_files:
            problems.append('mesh files differ from the parts table: missing %s, extra %s'
                            % (sorted(want_files - set(file_link)), sorted(set(file_link) - want_files)))
        if worst > 1e-6:
            problems.append('some STL is not on its assembly coordinates at the zero pose (max matrix deviation %.3g)' % worst)
        link_of_urdf = {}
        jcheck = {}
        for J in META['joints']:
            jn = 'T%d' % J['id']
            j = U.joints.get(jn)
            if j is None:
                problems.append(jn + ' (' + J['name'] + ') is missing in the URDF')
                continue
            child = j.find('child').get('link')
            link_of_urdf[J['child']] = child
            Tc = U.T(child, {})
            axw = Tc[:3, :3] @ np.array([float(s) for s in j.find('axis').get('xyz').split()])
            owned = {fn for fn, ln in file_link.items() if ln == child}
            want = {d['file'] for d in META['parts'].values() if d['link'] == J['child']}
            e = dict(name=J['name'], type=j.get('type'), pos_err_mm=float(np.linalg.norm(Tc[:3, 3] - J['origin_mm'])),
                     axis_err=float(np.linalg.norm(axw - J['axis'])), parts_match=owned == want)
            bad = e['pos_err_mm'] > 1e-3 or e['axis_err'] > 1e-6 or not e['parts_match'] or j.get('type') != J['type']
            lim = j.find('limit')
            if J.get('limits_deg') is not None and lim is not None and lim.get('lower') is not None:
                k = 1000.0 if J['type'] == 'prismatic' else 180.0 / math.pi
                e['limits'] = [round(float(lim.get('lower')) * k, 3), round(float(lim.get('upper')) * k, 3)]
                bad = bad or abs(e['limits'][0] - J['limits_deg'][0]) > 1e-2 or abs(e['limits'][1] - J['limits_deg'][1]) > 1e-2
            jcheck[jn] = e
            if bad:
                problems.append('joint %s (%s) differs from the spec: %s' % (jn, J['name'], json.dumps(e, ensure_ascii=False)))
        res['joint_check'] = jcheck
        # random poses against the product of exponentials of the joint table
        jt = {('T%d' % J['id']): J for J in META['joints']}
        base = META.get('base_link', 'base_link')
        chain_of = {}
        for J in META['joints']:
            ch = [J]
            while ch[0]['parent'] != base:
                ch.insert(0, next(K for K in META['joints'] if K['child'] == ch[0]['parent']))
            chain_of[J['id']] = ch
        rng = np.random.default_rng(7)
        worst_pose = 0.0
        for _ in range(100):
            q = {}
            for jn, J in jt.items():
                lo, hi = J['limits_deg'] if J.get('limits_deg') is not None else (-90, 90)
                v = rng.uniform(lo, hi)
                q[jn] = v / 1000.0 if J['type'] == 'prismatic' else math.radians(v)
            for J in META['joints']:
                jn = 'T%d' % J['id']
                if jn not in U.joints:
                    continue
                T = np.eye(4)
                for K in chain_of[J['id']]:
                    qq = q['T%d' % K['id']]
                    T = T @ motion(K['type'], K['axis'], K['origin_mm'], qq * 1000.0 if K['type'] == 'prismatic' else qq)
                child = U.joints[jn].find('child').get('link')
                TU = U.T(child, {k: (v * 1000.0 if jt[k]['type'] == 'prismatic' else v) for k, v in q.items()}) @ np.linalg.inv(U.T(child, {}))
                worst_pose = max(worst_pose, float(np.abs(TU - T).max()))
        res['poses'] = dict(random_poses=100, max_err_vs_joint_table=worst_pose)
        if worst_pose > 1e-6:
            problems.append('forward kinematics differs from the joint table at random poses (%.3g)' % worst_pose)
        # link masses
        servo_model = {J['servo_part']: J.get('servo') for J in META['joints'] if J.get('servo_part')}
        want_mass, unknown = {}, set()
        for pn, d in META['parts'].items():
            if d['target_g'] is not None:
                m = d['target_g']
            elif servo_model.get(pn) in SERVO_G:
                m = SERVO_G[servo_model[pn]]
            else:
                unknown.add(d['link']); m = 0.0
            want_mass[d['link']] = want_mass.get(d['link'], 0.0) + m
        got = {}
        for fn, ln in file_link.items():
            got.setdefault(ln, None)
        part_link = {d['file']: d['link'] for d in META['parts'].values()}
        per = {}
        for ln in {l for l in file_link.values()}:
            names = sorted({part_link.get(fn, '?') for fn, l2 in file_link.items() if l2 == ln})
            per[','.join(names)] = per.get(','.join(names), 0.0) + mass.get(ln, 0.0)
        err = {k: round(per.get(k, 0.0) - v, 3) for k, v in want_mass.items() if k not in unknown}
        res['mass_check'] = dict(expected_total_g=round(sum(want_mass.values()), 2), urdf_meshed_links_g=round(sum(per.values()), 2),
                                 link_error_g=err, links_with_unknown_servo_mass=sorted(unknown))
        if err and max(abs(v) for v in err.values()) > 0.1:
            problems.append('link mass differs from the target by more than 0.1 g: %s' % {k: v for k, v in err.items() if abs(v) > 0.1})

    # ---- simulators (optional)
    try:
        import mujoco
        m = mujoco.MjModel.from_xml_path(str(work / 'urdf' / 'robot_stl.xml'))
        d = mujoco.MjData(m)
        mujoco.mj_forward(m, d)
        res['mujoco'] = dict(nbody=m.nbody, njnt=m.njnt, nu=m.nu, ngeom=m.ngeom, total_mass_kg=round(float(m.body_mass.sum()), 6),
                             contacts_at_zero_pose=int(d.ncon), free_base=bool((m.jnt_type == 0).any()))
        if res['mujoco']['free_base'] and not a.free_base:
            notes.append('robot_stl.xml (MJCF) has a free joint on the root although Fixed Base was on: the URDF is fixed to the world, '
                         'the MJCF robot is not (it stands or falls on the floor in MuJoCo)')
    except ImportError:
        res['mujoco'] = 'mujoco not installed'
    except Exception as ex:
        res['mujoco'] = dict(error=repr(ex))
        problems.append('MuJoCo could not load robot_stl.xml: ' + repr(ex)[:300])
    if a.render:
        try:
            import pybullet as pb
            from PIL import Image
            cid = pb.connect(pb.DIRECT)
            rid = pb.loadURDF(str(urdf), useFixedBase=True)
            lo, hi = np.array(pb.getAABB(rid, -1))
            for i in range(pb.getNumJoints(rid)):
                b = np.array(pb.getAABB(rid, i))
                lo, hi = np.minimum(lo, b[0]), np.maximum(hi, b[1])
            c, size = (lo + hi) / 2, float(np.linalg.norm(hi - lo))
            for tag, dv in (('front', (1.6, 0.5, 0.35)), ('side', (0.3, -1.7, 0.3)), ('back', (-1.6, -0.5, 0.5))):
                eye = c + np.array(dv) * size * 0.75
                V = pb.computeViewMatrix(cameraEyePosition=eye.tolist(), cameraTargetPosition=c.tolist(), cameraUpVector=(0, 0, 1))
                P = pb.computeProjectionMatrixFOV(fov=40, aspect=1.0, nearVal=size * 0.02, farVal=size * 6)
                w, h, rgb, _, _ = pb.getCameraImage(800, 800, V, P, renderer=pb.ER_TINY_RENDERER, lightDirection=(1, 0.6, 1.5))
                Image.fromarray(np.reshape(np.array(rgb, np.uint8), (h, w, 4))[:, :, :3]).save('%s_%s.png' % (a.render, tag))
            pb.disconnect(cid)
            res['render'] = [a.render + '_front.png', a.render + '_side.png', a.render + '_back.png']
        except Exception as ex:
            res['render'] = dict(error=repr(ex))
    if a.exe.lower().endswith('.py'):
        res['backend'] = 'OpenJigWareNet (ojwnet.py)'
        notes.append('OpenJigWareNet exports every model as View = All. With openjigware 0.5.5 (checked 2026-12-30) the skeleton is then part '
                     'of collision and mass even when nothing is flagged below, so total mass can be too high: compare joints here, and '
                     'take mass, inertia and contact from the Windows export until the library has the skeleton fix.')
        rest = [p for p in problems if 'skeleton shapes went into the model' not in p and not p.startswith('link mass differs')]
        if len(rest) != len(problems):
            # this library exports every model as View = All; builds without the 2026-12-09 fix put the skeleton into collision and mass
            res['pass_except_skeleton'] = not rest
            notes.append('exported with OpenJigWareNet, which put the skeleton spheres and cylinders into collision and mass (the MakeUrdf fix '
                         'of 2026-12-09 is not in this library build). Joint positions, axes, limits and mimic are still exact: read '
                         'pass_except_skeleton. Do not use this URDF/MJCF for mass, inertia or contact; take those from the Windows export.')
    res['notes'] = notes
    res['problems'] = problems
    res['pass'] = not problems
    (work / 'check_report.json').write_text(json.dumps(res, indent=1, ensure_ascii=False), encoding='utf-8')
    short = {k: res[k] for k in ('geometry', 'links', 'zero_pose', 'poses', 'mass_check', 'mujoco', 'render') if k in res}
    short['mass_total_g'] = res['mass']['total_g']
    short['joints'] = ['%s %s origin %s axis %s%s' % (e['name'], e['type'], e['origin_mm'], e['axis'],
                                                     (' limits %s' % e['limits']) if 'limits' in e else '') for e in jl]
    short['log'] = res['export_log'][:14]
    short['notes'], short['problems'], short['pass'] = notes, problems, res['pass']
    for k in ('backend', 'pass_except_skeleton'):
        if k in res:
            short[k] = res[k]
    print(json.dumps(short, indent=1, ensure_ascii=False))
    return 0 if not problems else 1


if __name__ == '__main__':
    sys.exit(main())
