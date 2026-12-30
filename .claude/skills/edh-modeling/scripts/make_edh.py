"""Robot spec (joints + part meshes in assembly coordinates) -> MakeUrdf EDH text + per-part STL + parts table.

usage: python -X utf8 make_edh.py <spec.json> <out_dir> [<tools_dir>]

<tools_dir> = the folder build_tools.py filled.  Its traits.json says how the OpenJigWare build in use reads $jointrange
on a sliding joint (millimetres, or the older degrees-to-radians-as-metres reading).  It is needed only when the robot has a
limited prismatic joint; "prismatic_jointrange": "mm" | "deg" in the spec overrides it (EDH meant for another PC's build).

Writes <out_dir>/<name>_edh.txt (UTF-8, CRLF), <out_dir>/stl/<prefix><part>.stl (binary, mm) and
<out_dir>/edh_parts.json (what check_edh.py compares the export against).

Layout it produces ("world STL" recipe, see references/recipe-world-stl.md):
  every chain starts with Init=1 at the world origin; the frame is moved to each joint origin with translation-only
  lines, turned so that local Z = joint axis, the motor line follows, and the frame is turned back to world
  orientation.  So every @ line of a link is  offset = -(joint origin), rotation 0  and the STL files stay in assembly
  (world, zero pose) coordinates.

spec.json (lengths mm, angles deg, X forward / Y left / Z up, all positions at the CAD pose):
{
  "name": "myrobot",                     // output file name stem
  "prefix": "mr1_",                      // put in front of every STL file name (the MakeUrdf stl folder is shared)
  "comment": ["header comment line", ...],
  "mesh_dir": "meshes",                  // relative to the spec file
  "base_link": "base_link",
  "default_density": 1.24,               // g/cm^3 for parts without mass_g / density
  "joints": [
    {"name": "R_knee", "id": 13, "parent": "R_thigh", "child": "R_shin",
     "origin": [-6, -40, 70.5],          // joint axis point, world
     "axis": "+Y",                       // +X -X +Y -Y +Z -Z or [x, y, z]; positive rotation = right hand about it
     "type": "revolute",                 // revolute (default) | continuous | prismatic
     "limits": [0, 162],                 // optional -> $jointrange (deg; mm for a prismatic joint)
     "servo": "XC330-T288",              // optional -> $servo (model must be in the OpenJigWare servo table)
     "servo_part": "R_knee_servo"}       // optional: part whose mass comes from the servo table
  ],
  "chains": [{"name": "right leg", "joints": ["R_hip_yaw", "..."], "tcp": [0, 0, -22.5]}],
                                         // serial paths that start at the base link.  tcp = end point offset from the
                                         // last joint origin (world, CAD pose); it becomes the IK target of the chain
  "rezero": [{"joint": "R_elbow", "deg": 90}],
                                         // optional: make "joint turned by deg from the CAD pose" the new zero pose.
                                         // Meshes, joint origins/axes and tcp downstream are turned, limits shift by -deg
  "parts": {
    "R_shin": {"link": "R_shin", "file": "R_shin.stl",
               "mass_g": 14.9,           // or "density": 1.21, or nothing (default_density x mesh volume)
               "allowance_g": 0,         // extra mass riding on this part (wires, screws)
               "host": false,            // true = takes over the mass of parts under 1.5 g in the same link
               "color": "FFE6E7EA"}      // ARGB hex
  }
}
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
import trimesh

MAKEURDF_DENSITY = 1.05      # g/cm^3. MakeUrdf physics: part mass = 1.05 x STL volume + $extramass
SMALL_PART_G = 1.5           # parts lighter than this get no $extramass line (MakeUrdf lifts such parts to >= 1 g)
CARDINAL = {'+X': (1, 0, 0), '-X': (-1, 0, 0), '+Y': (0, 1, 0), '-Y': (0, -1, 0), '+Z': (0, 0, 1), '-Z': (0, 0, -1)}
# lines that turn a world-aligned frame so local Z = axis, and the lines that turn it back (verified by export)
ORIENT = {'+Z': ([], []),
          '-Z': (['[0,0,0,180],[-1,0,0]'], ['[0,0,0,-180],[-1,0,0]']),
          '+X': (['[0,0,90,90],[-1,0,0]'], ['[0,0,0,-90],[-1,0,0]', '[0,0,-90,0],[-1,0,0]']),
          '-X': (['[0,0,-90,90],[-1,0,0]'], ['[0,0,0,-90],[-1,0,0]', '[0,0,90,0],[-1,0,0]']),
          '+Y': (['[0,0,0,-90],[-1,0,0]'], ['[0,0,0,90],[-1,0,0]']),
          '-Y': (['[0,0,0,90],[-1,0,0]'], ['[0,0,0,-90],[-1,0,0]'])}
DIR = {'revolute': 0, 'prismatic': 2, 'continuous': 4}


def fnum(v, nd=4):
    s = ('%.' + str(nd) + 'f') % v
    s = s.rstrip('0').rstrip('.') if '.' in s else s
    return '0' if s in ('-0', '') else s


def dh(a=0.0, d=0.0, th=0.0, al=0.0, axis=-1, dirn=0, init=0, typ=None, num=None, note=''):
    tail = '' if typ is None else ',%d,%d' % (typ, num)
    s = '[%s,%s,%s,%s],[%d,%d,%d%s]' % (fnum(a), fnum(d), fnum(th), fnum(al), axis, dirn, init, tail)
    return s + ('   // ' + note if note else '')


def move(dx, dy, dz, typ=None, num=None, note=''):
    """Translate a world-aligned frame by (dx,dy,dz) and keep it world-aligned: Rz(phi) Tz Tx, then Rz(-phi)."""
    if abs(dx) < 1e-9 and abs(dy) < 1e-9:
        return [dh(d=dz, typ=typ, num=num, note=note)] if (abs(dz) > 1e-9 or typ is not None) else []
    r, phi = math.hypot(dx, dy), math.degrees(math.atan2(dy, dx))
    if abs(phi) < 1e-9:
        return [dh(a=r, d=dz, typ=typ, num=num, note=note)]
    return [dh(a=r, d=dz, th=phi, note=note), dh(th=-phi, typ=typ, num=num)]


def axis_vec(ax):
    v = np.array(CARDINAL[ax] if isinstance(ax, str) else ax, float)
    return v / np.linalg.norm(v)


def orient(ax):
    """(pre, post) EDH lines for an axis given as a cardinal name or a vector."""
    if isinstance(ax, str):
        return ORIENT[ax]
    v = axis_vec(ax)
    for name, c in CARDINAL.items():
        if np.allclose(v, c, atol=1e-9):
            return ORIENT[name]
    al = math.degrees(math.acos(max(-1.0, min(1.0, v[2]))))          # line [0,0,th,al] = Rz(th) Rx(al): z -> (s_th s_al, -c_th s_al, c_al)
    th = math.degrees(math.atan2(v[0], -v[1]))
    return ([dh(th=th, al=al)], [dh(al=-al), dh(th=-th)])


def argb(hexstr):
    v = int(hexstr, 16)
    return v - (1 << 32) if v >= (1 << 31) else v


def descendants(joints, link):
    out, todo = {link}, [link]
    while todo:
        cur = todo.pop()
        for j in joints:
            if j['parent'] == cur and j['child'] not in out:
                out.add(j['child']); todo.append(j['child'])
    return out


def main(spec_path, out_dir, tools_dir=None):
    spec_path, out = Path(spec_path), Path(out_dir)
    spec = json.loads(spec_path.read_text(encoding='utf-8'))
    pris = spec.get('prismatic_jointrange')
    if pris is None and tools_dir and (Path(tools_dir) / 'traits.json').exists():
        pris = json.loads((Path(tools_dir) / 'traits.json').read_text(encoding='utf-8')).get('prismatic_jointrange')
    name, prefix, base = spec['name'], spec.get('prefix', ''), spec.get('base_link', 'base_link')
    joints = [dict(j) for j in spec['joints']]
    for j in joints:
        j['origin'] = np.array(j['origin'], float)
        j['vec'] = axis_vec(j['axis'])
        j.setdefault('type', 'revolute')
    jby = {j['name']: j for j in joints}
    ids = [j['id'] for j in joints]
    assert len(set(ids)) == len(ids), 'joint ids must be unique (a repeated motor number makes a mimic joint)'
    chains = spec['chains']
    used = [n for c in chains for n in c['joints']]
    assert sorted(used) == sorted(jby), 'every joint must be in exactly one chain: %s' % sorted(set(jby) ^ set(used))
    for c in chains:
        prev = base
        for n in c['joints']:
            assert jby[n]['parent'] == prev, ('chain "%s": %s hangs on %s, not on %s. A chain must be a serial path from '
                                              'the base link (branches off a moving link are not supported here)'
                                              % (c['name'], n, jby[n]['parent'], prev))
            prev = jby[n]['child']
        c['tip'] = None if c.get('tcp') is None else np.array(c['tcp'], float)

    mesh_dir = spec_path.parent / spec.get('mesh_dir', '.')
    parts = {}
    for pname, p in spec['parts'].items():
        t = trimesh.load(str(mesh_dir / p['file']), force='mesh')
        t.merge_vertices()
        parts[pname] = dict(p, mesh=t)

    # ---- new zero pose: turn everything downstream of the joint, shift its limits
    for rz in spec.get('rezero', []):
        j = jby[rz['joint']]
        deg = float(rz['deg'])
        R = trimesh.transformations.rotation_matrix(math.radians(deg), j['vec'], j['origin'])
        down = descendants(joints, j['child'])
        for p in parts.values():
            if p['link'] in down:
                p['mesh'].apply_transform(R)
        for k in joints:
            if k['parent'] in down:
                k['origin'] = (R @ np.append(k['origin'], 1.0))[:3]
                k['vec'] = R[:3, :3] @ k['vec']
                k['axis'] = [float(v) for v in k['vec']]
        for c in chains:
            if c['tip'] is not None and jby[c['joints'][-1]]['child'] in down:
                c['tip'] = R[:3, :3] @ c['tip']
        if j.get('limits') is not None:
            j['limits'] = [j['limits'][0] - deg, j['limits'][1] - deg]

    # ---- parts: STL, volume, target mass, $extramass
    (out / 'stl').mkdir(parents=True, exist_ok=True)
    servo_parts = {j['servo_part'] for j in joints if j.get('servo_part')}
    dens = float(spec.get('default_density', 1.24))
    info = {}
    for pname, p in sorted(parts.items()):
        t = p['mesh']
        fn = prefix + pname.lower() + '.stl'
        t.export(str(out / 'stl' / fn))
        vol = float(t.volume) / 1000.0                                        # cm^3
        allow = float(p.get('allowance_g', 0.0))
        d = dict(link=p['link'], file=fn, volume_cm3=round(vol, 4), watertight=bool(t.is_watertight),
                 allowance_g=allow, colour=argb(p.get('color', 'FFE6E7EA')))
        if pname in servo_parts:
            d.update(kind='servo', target_g=None)                              # mass from the servo table of the model
        else:
            if 'mass_g' in p:
                target, kind = float(p['mass_g']), 'given'
            else:
                rho = float(p.get('density', dens))
                target, kind = vol * rho, 'density %.2f' % rho
            d.update(kind=kind, target_g=round(target + allow, 3), extramass_g=round(target + allow - MAKEURDF_DENSITY * vol, 3))
        info[pname] = d
    # parts under 1.5 g: no $extramass line, their difference goes to the host part of the link
    for link in {d['link'] for d in info.values()}:
        cand = [n for n, d in info.items() if d['link'] == link and 'extramass_g' in d]
        if not cand:
            continue
        hosts = [n for n in cand if spec['parts'][n].get('host')]
        host = hosts[0] if hosts else max(cand, key=lambda n: info[n]['target_g'])
        for n in cand:
            if n != host and info[n]['target_g'] < SMALL_PART_G:
                info[host]['extramass_g'] = round(info[host]['extramass_g'] + info[n]['extramass_g'], 3)
                info[host].setdefault('absorbs', []).append(n)
                info[n]['moved_to'] = host
                del info[n]['extramass_g']

    # ---- EDH
    L = ['// ' + c for c in spec.get('comment', [name])]
    L.append('// 좌표: X 앞, Y 왼쪽, Z 위, mm. 모든 STL 은 조립 좌표(0자세 월드) 그대로다. make_edh.py 로 생성')
    L.append('// 각 링크의 @ 줄 x,y,z = 그 링크 관절 위치의 음수, 회전 0. 모터 축 번호 n = 관절 이름 Tn')
    by_id = sorted(joints, key=lambda j: j['id'])
    if any(j.get('servo') for j in joints):
        L.append('// ---- 관절별 서보 기종 ----')
        for j in by_id:
            if j.get('servo'):
                mesh = (', ' + info[j['servo_part']]['file']) if j.get('servo_part') else ''
                L.append('$servo, T%d, %s%s   // %s' % (j['id'], j['servo'], mesh, j['name']))
    if any(j.get('limits') is not None for j in joints):
        L.append('// ---- 관절 가동범위 (URDF 기준, 도) ----')
        for j in by_id:
            if j.get('limits') is None:
                continue
            lo, hi = j['limits']
            if j['type'] == 'prismatic':
                # Build dependent.  Builds up to 2026-12-13 read the value as degrees and write radians into the URDF,
                # where the number means metres, so a stroke of L mm must be written as degrees(L / 1000).  The source
                # from 2026-12-25 on reads millimetres.  check_edh.py compares the exported limit with the spec.
                if pris == 'mm':
                    L.append('$jointrange, T%d, %s, %s   // %s: %s~%s mm (직선 관절, mm 로 읽는 빌드 기준)' % (j['id'], fnum(lo), fnum(hi), j['name'], fnum(lo), fnum(hi)))
                elif pris == 'deg':
                    L.append('$jointrange, T%d, %s, %s   // %s: %s~%s mm (직선 관절, 도로 읽는 옛 빌드 기준 = degrees(mm/1000). mm 로 읽는 빌드에서는 %s, %s 로 바꾼다)'
                             % (j['id'], fnum(math.degrees(lo / 1000.0), 6), fnum(math.degrees(hi / 1000.0), 6), j['name'], fnum(lo), fnum(hi), fnum(lo), fnum(hi)))
                else:
                    raise SystemExit('joint %s is a limited sliding joint: how $jointrange is read there depends on the OpenJigWare build. '
                                     'Pass the tools folder (make_edh.py spec out <tools_dir>) or set "prismatic_jointrange": "mm" | "deg" in the spec.' % j['name'])
            else:
                L.append('$jointrange, T%d, %s, %s   // %s' % (j['id'], fnum(lo), fnum(hi), j['name']))
    for line in spec.get('directives', []):                                   # e.g. $physics / $gain / $footcontact lines
        L.append(line)
    L.append('// ---- 질량 보정: 부품 질량 = %.2f g/cm3 x STL 부피 + extramass ----' % MAKEURDF_DENSITY)
    for pname, d in sorted(info.items(), key=lambda kv: (kv[1]['link'], kv[0])):
        if 'extramass_g' in d:
            L.append('$extramass, %s, %s   // %s %s %.1f g' % (d['file'], fnum(d['extramass_g'], 3), d['link'], d['kind'], d['target_g']))

    def stl_lines(link, org, jid):
        grp = '[0,-1]' if jid is None else '[1,%d]' % jid
        return ['@[%s,%d,1.0],%s,[%s,%s,%s],[0,0,0]' % (d['file'], d['colour'], grp, fnum(-org[0]), fnum(-org[1]), fnum(-org[2]))
                for n, d in sorted(info.items()) if d['link'] == link]

    for ci, c in enumerate(chains):
        L.append('')
        L.append('// ===== 체인 %d: %s (IK %d) =====' % (ci, c['name'], ci))
        L.append(dh(init=1, note='Init=1, 원점에서 새 체인'))
        if ci == 0:
            L.append('// -- %s --' % base)
            L += stl_lines(base, (0, 0, 0), None)
        cur = np.zeros(3)
        for n in c['joints']:
            j = jby[n]
            lim = '' if j.get('limits') is None else ', %s~%s' % (fnum(j['limits'][0]), fnum(j['limits'][1]))
            axs = j['axis'] if isinstance(j['axis'], str) else '(%s)' % ', '.join(fnum(v) for v in j['vec'])
            L.append('// -- %s : T%d, %s, 축 %s%s --' % (j['name'], j['id'], j['type'], axs, lim))
            L += move(*(j['origin'] - cur))
            pre, post = orient(j['axis'])
            L += pre
            L.append(dh(axis=j['id'], dirn=DIR[j['type']], note=j['name']))
            L += post
            L += stl_lines(j['child'], j['origin'], j['id'])
            cur = j['origin']
        if c['tip'] is not None:
            L += move(*c['tip'], typ=2, num=ci, note='끝점 (IK %d 목표)' % ci)
    (out / (name + '_edh.txt')).write_bytes(('\r\n'.join(L) + '\r\n').encode('utf-8'))

    links = {}
    for d in info.values():
        if d['target_g'] is not None:
            links[d['link']] = links.get(d['link'], 0.0) + d['target_g']
    meta = dict(name=name, prefix=prefix, base_link=base, makeurdf_density_g_cm3=MAKEURDF_DENSITY,
                joints=[dict(name=j['name'], id=j['id'], parent=j['parent'], child=j['child'], type=j['type'],
                             origin_mm=[round(float(v), 6) for v in j['origin']], axis=[round(float(v), 9) for v in j['vec']],
                             limits_deg=j.get('limits'), servo=j.get('servo'), servo_part=j.get('servo_part')) for j in joints],
                chains=[dict(name=c['name'], joints=c['joints'], tcp_mm=None if c['tip'] is None else [round(float(v), 6) for v in c['tip']])
                        for c in chains],
                link_mass_without_servos_g={k: round(v, 3) for k, v in sorted(links.items())}, parts=info)
    (out / 'edh_parts.json').write_text(json.dumps(meta, indent=1, ensure_ascii=False), encoding='utf-8')
    print(json.dumps(dict(edh=str(out / (name + '_edh.txt')), parts=len(info), edh_lines=len(L),
                          not_watertight=[k for k, v in info.items() if not v['watertight']],
                          moved_small_parts={k: v['moved_to'] for k, v in info.items() if 'moved_to' in v}), indent=1, ensure_ascii=False))


if __name__ == '__main__':
    main(*sys.argv[1:4])
