"""Extract this static GLB into native-import inputs without third-party packages.

Usage: python Tools/Art/extract_snowman.py input.glb output_directory
"""
import json
import struct
import sys
from pathlib import Path

source, output = Path(sys.argv[1]), Path(sys.argv[2])
output.mkdir(parents=True, exist_ok=True)
blob = source.read_bytes()
magic, version, total = struct.unpack_from('<III', blob)
assert magic == 0x46546C67 and version == 2 and total == len(blob)
at = 12
document = None
buffer = None
while at < len(blob):
    length, kind = struct.unpack_from('<II', blob, at)
    data = blob[at + 8:at + 8 + length]
    if kind == 0x4E4F534A:
        document = json.loads(data)
    elif kind == 0x004E4942:
        buffer = data
    at += 8 + length
assert document is not None and buffer is not None
assert not document.get('skins') and not document.get('animations'), 'This extractor handles static models.'
assert len(document['meshes']) == 1
for node in document['nodes']:
    assert not any(key in node for key in ('matrix', 'translation', 'rotation', 'scale')), 'Bake node transforms first.'
primitive, = document['meshes'][0]['primitives']
assert primitive.get('mode', 4) == 4


def read(index):
    accessor = document['accessors'][index]
    view = document['bufferViews'][accessor['bufferView']]
    count = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[accessor['type']]
    component = {5126: 'f', 5125: 'I', 5123: 'H', 5121: 'B'}[accessor['componentType']]
    fmt = '<' + component * count
    offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
    stride = view.get('byteStride', struct.calcsize(fmt))
    return [struct.unpack_from(fmt, buffer, offset + i * stride) for i in range(accessor['count'])]


position = read(primitive['attributes']['POSITION'])
normal = read(primitive['attributes']['NORMAL'])
uv = read(primitive['attributes']['TEXCOORD_0'])
indices = [x[0] for x in read(primitive['indices'])]
# glTF right-handed -> Unity left-handed; glTF texture top-left -> Unity bottom-left.
with (output / 'Snowman.meshdata').open('wb') as file:
    file.write(struct.pack('<III', 0x534E4F57, len(position), len(indices)))
    for p, n, tex in zip(position, normal, uv):
        file.write(struct.pack('<8f', -p[0], p[1], p[2], -n[0], n[1], n[2], tex[0], 1 - tex[1]))
    for i in range(0, len(indices), 3):
        file.write(struct.pack('<III', indices[i], indices[i + 2], indices[i + 1]))
for name, texture in [('Snowman-BaseColor.png', 0), ('Snowman-MetallicRoughness.png', 1)]:
    image = document['images'][document['textures'][texture]['source']]
    view = document['bufferViews'][image['bufferView']]
    start = view.get('byteOffset', 0)
    (output / name).write_bytes(buffer[start:start + view['byteLength']])
(output / source.name).write_bytes(blob)
(output / 'Source.json').write_text(json.dumps({'source': source.name, 'vertices': len(position), 'triangles': len(indices) // 3,
                                              'material': document['materials'][primitive['material']]}, indent=2) + '\n')
print(f'Extracted {len(position):,} vertices / {len(indices)//3:,} triangles from the supplied GLB.')
