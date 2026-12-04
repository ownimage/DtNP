"""Extract the supplied static-pose, skinned Top Hat Snowman GLB for Unity's native importer.

Usage: python Tools/Art/extract_top_hat_snowman.py input.glb output_directory
This intentionally handles this asset's single skinned primitive, not arbitrary glTF.
"""
import hashlib
import json
import math
import struct
import sys
from pathlib import Path


def extract(source, output):
    blob = source.read_bytes()
    assert struct.unpack_from('<III', blob) == (0x46546C67, 2, len(blob))
    chunks = {}
    at = 12
    while at < len(blob):
        length, kind = struct.unpack_from('<II', blob, at)
        chunks[kind] = blob[at + 8:at + 8 + length]
        at += 8 + length
    doc, data = json.loads(chunks[0x4E4F534A]), chunks[0x004E4942]
    assert not doc.get('animations') and not doc.get('extensionsRequired')
    mesh, = doc['meshes']
    primitive, = mesh['primitives']
    skin, = doc['skins']
    assert primitive.get('mode', 4) == 4
    mesh_node, = [i for i, n in enumerate(doc['nodes']) if 'mesh' in n]
    assert doc['nodes'][mesh_node]['mesh'] == 0 and doc['nodes'][mesh_node]['skin'] == 0

    def read(index):
        accessor = doc['accessors'][index]
        assert 'sparse' not in accessor and not accessor.get('normalized')
        view = doc['bufferViews'][accessor['bufferView']]
        assert view.get('buffer', 0) == 0
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[accessor['type']]
        fmt = '<' + {5126: 'f', 5125: 'I', 5123: 'H', 5121: 'B'}[accessor['componentType']] * width
        offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        stride = view.get('byteStride', struct.calcsize(fmt))
        return [struct.unpack_from(fmt, data, offset + i * stride) for i in range(accessor['count'])]

    attrs = primitive['attributes']
    assert set(attrs) == {'POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0'}
    p, n, uv, joints, weights = [read(attrs[k]) for k in ['POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0']]
    indices = [v[0] for v in read(primitive['indices'])]
    binds = read(skin['inverseBindMatrices'])
    assert len(binds) == len(skin['joints']) and len(indices) % 3 == 0
    assert all(len(a) == len(p) for a in [n, uv, joints, weights])
    assert all(0 <= i < len(p) for i in indices)
    assert all(math.isfinite(x) for row in p + n + uv + weights + binds for x in row)
    assert all(abs(sum(w) - 1) < .001 and min(w) >= 0 for w in weights)
    assert all(0 <= j < len(binds) for row in joints for j in row)
    parents = [-1] * len(doc['nodes'])
    for i, node in enumerate(doc['nodes']):
        assert 'matrix' not in node
        for child in node.get('children', []):
            assert parents[child] == -1
            parents[child] = i
    # Independently evaluate glTF skinning for the source pose. Supplied node
    # transforms can differ from the inverse-bind pose even without animations.
    def mul(a, b):
        return [[sum(a[row][k]*b[k][col] for k in range(4)) for col in range(4)] for row in range(4)]

    world = {}
    def node_world(index):
        if index in world:
            return world[index]
        node = doc['nodes'][index]
        x, y, z, w = node.get('rotation', [0, 0, 0, 1])
        t, s = node.get('translation', [0, 0, 0]), node.get('scale', [1, 1, 1])
        m = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w), t[0]],
             [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w), t[1]],
             [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y), t[2]], [0, 0, 0, 1]]
        for row in range(3):
            for col in range(3):
                m[row][col] *= s[col]
        world[index] = mul(node_world(parents[index]), m) if parents[index] >= 0 else m
        return world[index]
    matrices = [mul(node_world(joint), [[bind[col*4+row] for col in range(4)] for row in range(4)]) for joint, bind in zip(skin['joints'], binds)]
    rest = []
    for pos, joint, weight in zip(p, joints, weights):
        value = [sum(weight[k]*sum(matrices[joint[k]][row][col]*(*pos, 1)[col] for col in range(4)) for k in range(4)) for row in range(3)]
        rest.append((-value[0], value[1], value[2]))
    output.mkdir(parents=True, exist_ok=True)
    with (output / 'TopHatSnowman.restpose').open('wb') as f:
        for point in rest:
            f.write(struct.pack('<3f', *point))
    with (output / 'TopHatSnowman.rigdata').open('wb') as f:
        f.write(struct.pack('<6i', 0x44574152, len(p), len(indices), len(parents), len(binds), mesh_node))
        for pos, normal, tex, joint, weight in zip(p, n, uv, joints, weights):
            f.write(struct.pack('<8f4i4f', -pos[0], pos[1], pos[2], -normal[0], normal[1], normal[2], tex[0], 1-tex[1], *joint, *weight))
        for i in range(0, len(indices), 3):
            f.write(struct.pack('<3i', indices[i], indices[i+2], indices[i+1]))
        for i, node in enumerate(doc['nodes']):
            name = node.get('name', f'Node_{i}').encode('utf8')
            t, r, s = node.get('translation', [0, 0, 0]), node.get('rotation', [0, 0, 0, 1]), node.get('scale', [1, 1, 1])
            f.write(struct.pack('<ii', parents[i], len(name))); f.write(name)
            f.write(struct.pack('<10f', -t[0], t[1], t[2], r[0], -r[1], -r[2], r[3], *s))
        reflection = [-1, 1, 1, 1]
        for joint, matrix in zip(skin['joints'], binds):
            f.write(struct.pack('<i16f', joint, *[matrix[col*4+row]*reflection[row]*reflection[col] for col in range(4) for row in range(4)]))
    material = doc['materials'][primitive['material']]['pbrMetallicRoughness']
    for key, name in [('baseColorTexture', 'TopHatSnowman-BaseColor.png'), ('metallicRoughnessTexture', 'TopHatSnowman-MetallicRoughness.png')]:
        image = doc['images'][doc['textures'][material[key]['index']]['source']]
        assert image['mimeType'] == 'image/png'
        view = doc['bufferViews'][image['bufferView']]
        start = view.get('byteOffset', 0)
        (output / name).write_bytes(data[start:start+view['byteLength']])
    (output / source.name).write_bytes(blob)
    report = {'source': source.name, 'sha256': hashlib.sha256(blob).hexdigest(), 'vertices': len(p), 'triangles': len(indices)//3, 'joints': len(binds), 'animations': 0,
              'notes': 'Original joint names/hierarchy retained; not a validated Unity Humanoid rig. The native importer partitions the hat for procedural attack animation.'}
    (output / 'Source.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report))


if __name__ == '__main__':
    extract(Path(sys.argv[1]), Path(sys.argv[2]))
