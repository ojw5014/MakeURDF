"""EDH text for one parallel link (parallelogram four-bar) driven by one motor, optionally checked by a real export.

usage: python -X utf8 make_parallel_link.py --spacing 30 --length 120 --angle 45 --motor 1 [options]

  --spacing S     distance between the two base pivots A and B (mm)
  --length L      length of both links (mm)
  --angle A       starting angle of the links, degrees BELOW the forward horizontal (+X).  0 = straight forward,
                  90 = straight down, negative = upward
  --motor N       motor number.  It is written three times: that repetition is what makes the parallel link
  --base-angle B  direction from pivot A to pivot B, degrees below the forward horizontal (default 0 = B in front of A;
                  90 = B under A)
  --origin X Y Z  position of pivot A (mm, default 0 0 0)
  --limits LO HI  $jointrange for the motor (degrees, optional)
  --no-shapes     DH lines only (a skeleton robot: export it with View = All)
  --out FILE      write the EDH (UTF-8, CRLF) there instead of printing it
  --verify TOOLS WORK   export with <TOOLS>/MakeUrdfExport.exe into <WORK> and check that the loop stays closed

How it works (the same idea as the OMX gripper and the MAX-E1 legs among the MakeUrdf examples):
  chain 1:  pivot A -> motor N (Dir 0, +q) -> along link 1 -> motor N again with Dir 1 (-q) -> coupler
            The second use cancels the first, so the coupler keeps the direction of the base bar at every angle.
  chain 2:  starts at the base again, goes to pivot B, uses motor N a third time (Dir 0, +q) -> link 2.
  A motor number that is used again becomes a mimic joint, so the URDF has one driven joint T<N> and two followers.
  The linkage turns in the vertical X-Z plane.  Each chain starts with [0,0,0,-90],[-1,0,1]: after it local X = forward,
  local Y = down and local Z = world +Y, so the motor axis is +Y and a positive motor angle swings the links further DOWN.

The loop is closed by arithmetic, not by a joint: URDF is a tree, link 2 ends where the coupler ends because both follow
the same motor.  In a simulator link 2 therefore carries no load; add a connect/equality constraint there if it must.
"""
import argparse
import json
import math
import subprocess
import sys
from pathlib import Path

import numpy as np

HERE = Path(__file__).resolve().parent


def f(v):
    s = ('%.4f' % v).rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


def build(a):
    S, L, A, B, N = a.spacing, a.length, a.angle, a.base_angle, a.motor
    ox, oy, oz = a.origin
    W, T = max(4.0, round(min(S, L) * 0.2, 1)), max(3.0, round(min(S, L) * 0.15, 1))      # bar width (in plane) and thickness
    grp = '[1,%d]' % N

    def bar(length, colour, group):
        # #7 box: X and Z centred on the given point, Y from -size to 0 (so +W/2 centres it on the line)
        return '@[#7,%d,1.0],%s,[%s,%s,0],[0,0,0],[%s,%s,%s,4,0]' % (colour, group, f(length / 2), f(W / 2), f(length), f(W), f(T))

    def start():
        # Init=1, then a turn about X: afterwards local X = forward (+X), local Y = down (-Z), local Z = +Y.
        # In this frame "Theta" turns in the vertical plane and a positive angle points further down.
        lines = ['[0,0,0,-90],[-1,0,1]']
        if abs(ox) > 1e-9 or abs(oz) > 1e-9 or abs(oy) > 1e-9:
            lines.append('[%s,%s,0,0],[-1,0,0]   // 피벗 A 위치로 (앞 %s, 왼쪽 %s)' % (f(ox), f(oy), f(ox), f(oy)))
            if abs(oz) > 1e-9:
                lines += ['[0,0,90,0],[-1,0,0]', '[%s,0,0,0],[-1,0,0]   // 위로 %s' % (f(-oz), f(oz)), '[0,0,-90,0],[-1,0,0]']
        return lines

    E = ['// 평행 링크 (평행사변형 4절 링크) 1개: 바닥 피벗 간격 %s mm, 링크 길이 %s mm, 처음 각도 아래로 %s 도, 모터 %d' % (f(S), f(L), f(A), N),
         '// 같은 모터 번호를 세 번 쓴다: 링크 1 (Dir 0), 링크 1 끝에서 회전 상쇄 (Dir 1), 링크 2 (Dir 0). 둘째·셋째는 mimic 관절로 나간다.',
         '// 좌표: X 앞, Y 왼쪽, Z 위. 링크는 X-Z 수직면에서 돌고, 모터 각도 + 는 링크가 더 아래로 내려가는 방향이다.']
    if a.limits:
        E.append('$jointrange, T%d, %s, %s' % (N, f(a.limits[0]), f(a.limits[1])))
    def turn(deg, note=''):
        return [] if abs(deg) < 1e-9 else ['[0,0,%s,0],[-1,0,0]%s' % (f(deg), ('   // ' + note) if note else '')]

    E += ['', '// ---- 체인 1: 바닥 -> 링크 1 -> 커플러 ----'] + start()
    if not a.no_shapes:
        E += turn(B, '바닥 막대 방향 (A -> B)') + [bar(S, -8355712, '[0,-1]') + '   // 바닥 막대'] + turn(-B)
    E += turn(A, '처음 각도 (아래로 %s 도)' % f(A)) + ['[0,0,0,0],[%d,0,0]   // 모터 %d : 피벗 A' % (N, N)]
    if not a.no_shapes:
        E.append(bar(L, -1644566, grp) + '   // 링크 1')
    E += ['[%s,0,0,0],[-1,0,0]   // 링크 1 길이' % f(L),
          '[0,0,0,0],[%d,1,0]   // 모터 %d 다시 (Dir 1) : 회전 상쇄 -> 커플러가 바닥 막대와 평행 유지' % (N, N)
          ] + turn(B - A, '처음 각도 되돌리기 (커플러는 바닥 막대와 같은 방향)')
    if not a.no_shapes:
        E.append(bar(S, -8355712, grp) + '   // 커플러')
    E += ['[%s,0,0,0],[-1,0,0,2,0]   // 커플러 끝 = 링크 2 가 만나는 점 (IK 0 끝점)' % f(S),
          '', '// ---- 체인 2: 바닥 -> 링크 2 (베이스에서 다시 출발) ----'] + start()
    E += turn(B) + ['[%s,0,0,0],[-1,0,0]   // 피벗 B (A 에서 %s mm)' % (f(S), f(S))] + turn(A - B, '처음 각도 (아래로 %s 도)' % f(A))
    E += ['[0,0,0,0],[%d,0,0]   // 모터 %d 다시 : 피벗 B, 링크 1 과 같이 돈다' % (N, N)]
    if not a.no_shapes:
        E.append(bar(L, -1644566, grp) + '   // 링크 2')
    E.append('[%s,0,0,0],[-1,0,0]   // 링크 2 길이' % f(L))
    return '\r\n'.join(E) + '\r\n'


def verify(a, edh_path, tools, work):
    """Export and check: one driven joint + two followers, and the end of the coupler stays on the end of link 2."""
    sys.path.insert(0, str(HERE))
    import check_edh
    work = Path(work).resolve()
    view = 'All' if a.no_shapes else 'STL'
    subprocess.run([sys.executable, '-X', 'utf8', str(HERE / 'check_edh.py'), str(Path(tools).resolve() / 'MakeUrdfExport.exe'), str(edh_path),
                    str(work.parent), str(work), '--view', view], capture_output=True, timeout=900)
    rep = json.loads((work / 'check_report.json').read_text(encoding='utf-8'))
    U = check_edh.Urdf(work / 'urdf' / 'robot_stl.urdf')
    N = a.motor
    main = [j for j in rep['joints'] if j['name'] == 'T%d' % N]
    mim = [j for j in rep['joints'] if 'mimic' in j]
    out = dict(joints=[(j['name'], j['type'], j.get('mimic', 'driven')) for j in rep['joints']], problems=list(rep['problems']))
    if len(main) != 1 or len(mim) != 2:
        out['problems'].append('expected one driven joint T%d and two mimic joints' % N)
        return out
    mult = {j['name']: float(j['mimic'].split(' x ')[1]) for j in mim}
    ox, oy, oz = a.origin
    A0 = np.array([ox, oy, oz], float)
    d = lambda deg: np.array([math.cos(math.radians(deg)), 0.0, -math.sin(math.radians(deg))])
    B0 = A0 + a.spacing * d(a.base_angle)
    D0 = B0 + a.length * d(a.angle)                                # where coupler and link 2 meet at the zero pose
    # coupler = the follower whose frame sits at the end of link 1; link 2 = the follower at pivot B
    C0 = A0 + a.length * d(a.angle)
    coup = min(mim, key=lambda j: np.linalg.norm(np.array(j['origin_mm']) - C0))
    lnk2 = min(mim, key=lambda j: np.linalg.norm(np.array(j['origin_mm']) - B0))
    out['zero_pose'] = dict(pivot_A=main[0]['origin_mm'], link1_end=coup['origin_mm'], pivot_B=lnk2['origin_mm'],
                            expected=dict(pivot_A=A0.round(4).tolist(), link1_end=C0.round(4).tolist(), pivot_B=B0.round(4).tolist()))
    if coup is lnk2 or np.linalg.norm(np.array(coup['origin_mm']) - C0) > 1e-3 or np.linalg.norm(np.array(lnk2['origin_mm']) - B0) > 1e-3 \
            or np.linalg.norm(np.array(main[0]['origin_mm']) - A0) > 1e-3:
        out['problems'].append('pivots are not where the dimensions put them at the zero pose')
    worst_gap, worst_tilt, rows = 0.0, 0.0, []
    for q in (-60, -30, -10, 10, 30, 60):
        qq = {'T%d' % N: math.radians(q)}
        qq.update({k: m * math.radians(q) for k, m in mult.items()})
        hom = np.append(D0, 1.0)
        Tc = U.T(coup['child'], qq) @ np.linalg.inv(U.T(coup['child'], {}))
        Tl = U.T(lnk2['child'], qq) @ np.linalg.inv(U.T(lnk2['child'], {}))
        gap = float(np.linalg.norm((Tc @ hom)[:3] - (Tl @ hom)[:3]))
        tilt = float(math.degrees(math.acos(max(-1.0, min(1.0, (np.trace(Tc[:3, :3]) - 1) / 2)))))
        want = B0 + a.length * d(a.angle + q)                       # a positive motor angle must swing the links further down
        rows.append(dict(motor_deg=q, coupler_end=[round(float(v), 3) for v in (Tc @ hom)[:3]], gap_mm=round(gap, 6), coupler_tilt_deg=round(tilt, 6),
                         off_expected_mm=round(float(np.linalg.norm((Tl @ hom)[:3] - want)), 6)))
        worst_gap, worst_tilt = max(worst_gap, gap), max(worst_tilt, tilt)
    out['poses'] = rows
    out['worst_gap_mm'], out['worst_coupler_tilt_deg'] = round(worst_gap, 6), round(worst_tilt, 6)
    if worst_gap > 1e-3:
        out['problems'].append('the coupler end leaves the end of link 2 by %.4f mm: the loop does not stay closed' % worst_gap)
    if worst_tilt > 1e-3:
        out['problems'].append('the coupler turns by %.4f deg: it should keep its direction' % worst_tilt)
    if max(r['off_expected_mm'] for r in rows) > 1e-3:
        out['problems'].append('a positive motor angle does not swing the links down by that angle (direction or mimic multiplier differs)')
    out['mass_total_g'], out['geometry'] = rep['mass']['total_g'], rep['geometry']
    out['pass'] = not out['problems']
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--spacing', type=float, required=True); ap.add_argument('--length', type=float, required=True)
    ap.add_argument('--angle', type=float, default=0.0); ap.add_argument('--motor', type=int, default=1)
    ap.add_argument('--base-angle', type=float, default=0.0); ap.add_argument('--origin', type=float, nargs=3, default=[0.0, 0.0, 0.0])
    ap.add_argument('--limits', type=float, nargs=2); ap.add_argument('--no-shapes', action='store_true')
    ap.add_argument('--out'); ap.add_argument('--verify', nargs=2, metavar=('TOOLS', 'WORK'))
    a = ap.parse_args()
    if abs(math.sin(math.radians(a.angle - a.base_angle))) < 1e-6:
        print('warning: the links lie along the base bar at the zero pose (a flat parallelogram)', file=sys.stderr)
    edh = build(a)
    if a.out:
        Path(a.out).write_text(edh, encoding='utf-8', newline='')
    if a.verify:
        p = Path(a.out) if a.out else Path(a.verify[1]).resolve().parent / 'parallel_link_edh.txt'
        if not a.out:
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text(edh, encoding='utf-8', newline='')
        res = verify(a, p.resolve(), a.verify[0], a.verify[1])
        print(json.dumps(res, indent=1, ensure_ascii=False))
        return 0 if res.get('pass') else 1
    if not a.out:
        sys.stdout.reconfigure(encoding='utf-8')
        print(edh.replace('\r\n', '\n'), end='')
    return 0


if __name__ == '__main__':
    sys.exit(main())
