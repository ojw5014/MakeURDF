"""Fusion 360 (read-only): one STL per part in assembly (world) coordinates, mm, plus parts.json.

This is a script to run INSIDE Fusion (for example through the Fusion MCP `exec ... --readonly`), not with plain
Python.  Edit the three settings below first.

Rule it follows: link = name of a top-level occurrence, part = name of the component that owns the visible bodies
(searched through all nesting levels).  Several visible bodies of one component become one STL.  It stops without
writing anything unless every joint is at zero and every top-level occurrence transform is identity, because the STL
files are only useful when they are all in the same zero pose.

Output: <OUT>/<link>__<part>.stl and <OUT>/parts.json  {part: {link, file, bodies, volume_mm3, bbox_mm}}
The parts.json "parts" table is what make_edh.py spec "parts" entries are filled from (link, file).
The STL header is left empty on purpose (no document or user names in files that may be published).
"""
import adsk.core, adsk.fusion, json, os, struct

OUT = r'C:/path/to/meshes/'          # must end with a slash
DOC_PREFIX = 'my_robot'              # the open document whose name starts with this is used; never the active one by accident
EXTRA_ROOT = {}                      # root-level bodies to include: {'body name': ('link', 'part')}
ID = [1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0]


def tri(body):
    mc = body.meshManager.createMeshCalculator()
    mc.setQuality(adsk.fusion.TriangleMeshQualityOptions.NormalQualityTriangleMesh)
    m = mc.calculate()
    return m.nodeCoordinatesAsDouble, m.nodeIndices


def write(path, meshes):
    n = sum(len(f) // 3 for v, f in meshes)
    with open(path, 'wb') as fh:
        fh.write(b''.ljust(80, b' ')); fh.write(struct.pack('<I', n))
        for v, f in meshes:
            for i in range(0, len(f), 3):
                fh.write(struct.pack('<3f', 0, 0, 0))
                for k in f[i:i + 3]:
                    fh.write(struct.pack('<3f', v[3 * k] * 10, v[3 * k + 1] * 10, v[3 * k + 2] * 10))   # cm -> mm
                fh.write(b'\0\0')


def run(_context):
    app = adsk.core.Application.get()
    docs = [d for d in app.documents if d.name.startswith(DOC_PREFIX)]
    if not docs:
        print(json.dumps({'abort': True, 'reason': 'no open document starts with ' + DOC_PREFIX})); return
    doc = docs[0]
    des = adsk.fusion.Design.cast(doc.products.itemByProductType('DesignProductType'))
    root = des.rootComponent
    bad = [o.name for o in root.occurrences if [round(x, 6) for x in o.transform2.asArray()] != ID]
    nz = []
    for j in root.allJoints:
        m = j.jointMotion
        if hasattr(m, 'rotationValue') and abs(m.rotationValue) > 1e-9: nz.append(j.name)
        if hasattr(m, 'slideValue') and abs(m.slideValue) > 1e-9: nz.append(j.name)
    if bad or nz:
        print(json.dumps({'abort': True, 'non_identity': bad, 'nonzero_joints': nz})); return
    os.makedirs(OUT, exist_ok=True)
    groups = {}

    def walk(link, occ):
        for b in occ.bRepBodies:
            if b.isVisible:
                part = occ.component.name.replace(' (1)', '')
                groups.setdefault((link, part), []).append(b)
        for c in occ.childOccurrences:
            walk(link, c)
    for o in root.occurrences:
        walk(o.name[:-2] if o.name.endswith(':1') else o.name, o)
    for b in root.bRepBodies:
        if b.name in EXTRA_ROOT:
            groups.setdefault(EXTRA_ROOT[b.name], []).append(b)
    info = {}
    for (link, part), bodies in sorted(groups.items()):
        fn = '%s__%s.stl' % (link, part)
        write(OUT + fn, [tri(b) for b in bodies])
        bb = None
        for b in bodies:
            x = b.boundingBox
            v = [x.minPoint.x, x.minPoint.y, x.minPoint.z, x.maxPoint.x, x.maxPoint.y, x.maxPoint.z]
            bb = v if bb is None else [min(bb[i], v[i]) if i < 3 else max(bb[i], v[i]) for i in range(6)]
        info[part] = dict(link=link, file=fn, bodies=[b.name for b in bodies], n_bodies=len(bodies),
                          volume_mm3=round(sum(b.volume for b in bodies) * 1000, 3), bbox_mm=[round(c * 10, 3) for c in bb])
    meta = dict(version=doc.dataFile.versionNumber if doc.dataFile else None, parts=info)
    json.dump(meta, open(OUT + 'parts.json', 'w'), indent=1, ensure_ascii=True)
    print(json.dumps({'n': len(info), 'version': meta['version']}))
