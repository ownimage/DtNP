"""Extract the supplied static Stone/Coal Mine GLBs without a Unity glTF dependency.

python Tools/Art/extract_stone_mine.py input.glb Assets/Buildings/StoneMine/Source
Optional third argument: CoalMine. Validates one untransformed textured primitive.
"""
import hashlib
import json
import math
import struct
import sys
from pathlib import Path


def extract(source, output, asset_name="StoneMine"):
    blob = source.read_bytes()
    assert struct.unpack_from('<III', blob) == (0x46546C67, 2, len(blob))
    chunks, at = {}, 12
    while at < len(blob):
        length, kind = struct.unpack_from('<II', blob, at)
        chunks[kind] = blob[at + 8:at + 8 + length]
        at += length + 8
    doc, data = json.loads(chunks[0x4E4F534A]), chunks[0x004E4942]
    assert not doc.get('animations') and not doc.get('skins') and not doc.get('extensionsRequired')
    assert all(not any(k in n for k in ['matrix', 'translation', 'rotation', 'scale']) for n in doc['nodes'])
    mesh, = doc['meshes']
    primitive, = mesh['primitives']
    assert primitive.get('mode', 4) == 4
    assert primitive['attributes'].keys() == {'POSITION', 'NORMAL', 'TEXCOORD_0'}

    def read(index):
        a = doc['accessors'][index]
        assert 'sparse' not in a and not a.get('normalized')
        v = doc['bufferViews'][a['bufferView']]
        fmt = '<' + {5126: 'f', 5125: 'I'}[a['componentType']] * {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
        start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return [struct.unpack_from(fmt, data, start + i * v.get('byteStride', struct.calcsize(fmt))) for i in range(a['count'])]

    positions, normals, uv = [read(primitive['attributes'][k]) for k in ['POSITION', 'NORMAL', 'TEXCOORD_0']]
    indices = [x[0] for x in read(primitive['indices'])]
    assert len(positions) == len(normals) == len(uv) and len(indices) % 3 == 0
    assert all(0 <= i < len(positions) for i in indices)
    assert all(math.isfinite(x) for row in positions + normals + uv for x in row)
    output.mkdir(parents=True, exist_ok=True)
    with (output / (asset_name + '.meshdata')).open('wb') as f:
        f.write(struct.pack('<3i', 0x4D494E45, len(positions), len(indices)))
        for p, n, t in zip(positions, normals, uv):
            f.write(struct.pack('<8f', -p[0], p[1], p[2], -n[0], n[1], n[2], t[0], 1-t[1]))
        for i in range(0, len(indices), 3):
            f.write(struct.pack('<3i', indices[i], indices[i+2], indices[i+1]))
    material = doc['materials'][primitive['material']]['pbrMetallicRoughness']
    for key, name in [('baseColorTexture', 'BaseColor.png'), ('metallicRoughnessTexture', 'MetallicRoughness.png')]:
        img = doc['images'][doc['textures'][material[key]['index']]['source']]
        assert img['mimeType'] == 'image/png'
        v = doc['bufferViews'][img['bufferView']]
        start = v.get('byteOffset', 0)
        (output / name).write_bytes(data[start:start+v['byteLength']])
    (output / source.name).write_bytes(blob)
    report = dict(source=source.name, sha256=hashlib.sha256(blob).hexdigest(), vertices=len(positions), triangles=len(indices)//3)
    (output / 'Source.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report))


if __name__ == '__main__':
    extract(Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3] if len(sys.argv) > 3 else "StoneMine")
