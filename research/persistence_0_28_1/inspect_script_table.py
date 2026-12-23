"""Read-only script stream metadata; ported from installed PersistReader/PersistedClass.

Does not deserialize gameplay objects, resolve object references, or edit a save.
"""
from pathlib import Path
import argparse, collections, hashlib, json, struct


class Reader:
    def __init__(self, data, pos=0):
        self.data, self.pos = data, pos

    def unpack(self, fmt):
        value = struct.unpack_from('<' + fmt, self.data, self.pos)[0]
        self.pos += struct.calcsize('<' + fmt)
        return value

    def byte(self):
        return self.unpack('B')

    def string(self):
        # System.IO.BinaryReader string: unsigned little-endian base-128 length.
        length, shift = 0, 0
        while True:
            b = self.byte()
            length |= (b & 127) << shift
            if not b & 128:
                break
            shift += 7
            assert shift <= 28
        value = self.data[self.pos:self.pos + length].decode('utf8')
        self.pos += length
        return value

    def compressed_int(self):
        # ScriptCore.Persist.ReadCompressedInt: signed big-endian base-128.
        value, bits = 0, 0
        while True:
            b = self.byte()
            value = (value << 7) | (b & 127)
            bits += 7
            if not b & 128:
                break
        if value & (1 << (bits - 1)):
            value -= 1 << bits
        return value

    def encoded_type(self):
        b = self.byte()
        if b in (0, 4):
            return self.string() + ('+<>' if b == 4 else '')
        if b in (1, 2, 3):
            return self.encoded_type() + {1: '*', 2: '&', 3: '[]'}[b]
        if b & 240 == 16:
            return self.encoded_type() + '[' + ',' * (b & 15) + ']'
        if b & 240 == 32:
            name = self.encoded_type()
            return name + '<' + ', '.join(self.encoded_type() for _ in range((b & 15) + 1)) + '>'
        raise ValueError(('unknown encoded type', b, self.pos - 1))


def inspect(path):
    data = path.read_bytes()
    version, signature, num_classes, num_objects, classes_offset, objects_offset, keys_offset = struct.unpack_from('<7i', data)
    assert version == 1280 and signature == 1397375567, 'Only the installed current format is supported.'
    reader = Reader(data, classes_offset)
    classes = []
    for index in range(num_classes):
        name = reader.encoded_type()
        count = reader.compressed_int()
        fields = [(reader.string(), reader.byte()) for _ in range(max(count, 0))]
        classes.append(dict(index=index, name=name, fields=fields, field_count=count))
    assert reader.pos == keys_offset, (reader.pos, keys_offset)
    offsets = struct.unpack_from('<' + 'i' * num_objects, data, objects_offset)
    instances = collections.defaultdict(list)
    for index, offset in enumerate(offsets):
        assert 0 <= offset < objects_offset
        # PersistedTypeCode.ObjectInst = 16; followed by Int32 class table index.
        if data[offset] == 16:
            class_index = struct.unpack_from('<i', data, offset + 1)[0]
            assert 0 <= class_index < len(classes)
            instances[class_index].append(dict(object_index=index, offset=offset))
    relevant = []
    for c in classes:
        if c['name'].startswith('Elanvr.') or c['name'] in ('Sims3.SimIFace.PersistStatic',):
            relevant.append(dict(c, direct_instances=instances[c['index']]))
    return dict(path=str(path), sha256=hashlib.sha256(data).hexdigest(), version=version,
                num_classes=num_classes, num_objects=num_objects,
                class_table_end=reader.pos, relevant_classes=relevant,
                limits='Counts only top-level ObjectInst entries. Does not decode references, nested values, protected instances, or execute native deserialization.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('stream', type=Path)
    parser.add_argument('--out', type=Path)
    args = parser.parse_args()
    report = inspect(args.stream)
    result = json.dumps(report, indent=2, ensure_ascii=False)
    if args.out:
        args.out.write_text(result, encoding='utf8')
    print(json.dumps(dict(version=report['version'], classes=report['num_classes'], objects=report['num_objects'],
                         types=[dict(name=c['name'], direct_instances=len(c['direct_instances'])) for c in report['relevant_classes']]), indent=2))
