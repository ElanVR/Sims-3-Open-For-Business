"""Small read-only Sims 3 DBPF index inspector for this conversion project."""
import os
import struct
from collections import Counter


_LEGACY = None


def _legacy_keys():
    """0.39.0 renamed the mod's name prefix, which changed every name-derived instance. Packages released before
    it keep their bytes (they are baselines); their index keys are translated on read so lookups by today's names
    find the same resources. Table: .project/legacy_keys_0390.bin (old instance -> new instance)."""
    global _LEGACY
    if _LEGACY is None:
        raw = open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '.project',
                                'legacy_keys_0390.bin'), 'rb').read()
        magic, n64, n56 = struct.unpack_from('<4sII', raw, 0)
        head = 16 if magic == b'LK3A' else 12
        pairs = struct.iter_unpack('<QQ', raw[head:])
        h64 = dict(next(pairs) for _ in range(n64))
        m56 = dict(next(pairs) for _ in range(n56))
        h64.update(dict(pairs))  # native clip keys take priority over the plain name hash
        _LEGACY = (h64, m56)
    return _LEGACY


def legacy_translate(entries):
    h64, m56 = _legacy_keys()
    if not any(e[2] in h64 or e[2] & 0x00FFFFFFFFFFFFFF in m56 for e in entries):
        return entries
    mask = 0x00FFFFFFFFFFFFFF
    out = []
    for e in entries:
        inst = e[2]
        if inst in h64:
            inst = h64[inst]
        elif inst & mask in m56:
            inst = (inst & ~mask & 0xFFFFFFFFFFFFFFFF) | m56[inst & mask]
        out.append(e[:2] + (inst,) + e[3:])
    return out


_LEGACY_PATHS = set()


def read_index(path, raw_keys=False):
    """raw_keys=True returns the instances exactly as stored (no legacy translation)."""
    entries = _read_index(path)
    if raw_keys:
        return entries
    translated = legacy_translate(entries)
    if translated is not entries:
        _LEGACY_PATHS.add(os.path.abspath(path))
    return translated


def _read_index(path):
    size = os.path.getsize(path)
    with open(path, "rb") as f:
        header = f.read(96)
        if header[:4] != b"DBPF":
            raise ValueError(f"Not DBPF: {path}")
        major, minor = struct.unpack_from("<II", header, 4)
        count = struct.unpack_from("<I", header, 36)[0]
        index_size = struct.unpack_from("<I", header, 44)[0]
        index_version = struct.unpack_from("<I", header, 60)[0]
        index_pos = struct.unpack_from("<I", header, 64)[0]
        if not (major == 2 and index_version == 3 and index_pos + index_size <= size):
            raise ValueError((path, major, minor, count, index_size, index_version, index_pos, size))
        f.seek(index_pos)
        raw = f.read(index_size)
    index_type = struct.unpack_from("<I", raw)[0]
    pos = 4
    shared = {}
    for i in range(8):
        if index_type & (1 << i):
            shared[i] = struct.unpack_from("<I", raw, pos)[0]
            pos += 4
    entries = []
    for _ in range(count):
        values = []
        for i in range(8):
            if i in shared:
                values.append(shared[i])
            else:
                values.append(struct.unpack_from("<I", raw, pos)[0])
                pos += 4
        typ, group, hi, lo, offset, packed, memsize, flags = values
        filesize = packed & 0x7fffffff
        if offset + filesize > size:
            raise ValueError(f"Out of bounds: {path} {offset} {filesize}")
        entries.append((typ, group, (hi << 32) | lo, offset, filesize, memsize, flags))
    if pos != len(raw):
        raise ValueError(f"Index size mismatch: {path} {pos} != {len(raw)}")
    return entries


def qfs_decompress(data):
    if data[1] != 0xFB or data[0] & 0x10 == 0:
        raise ValueError("Unsupported QFS header")
    n = 4 if data[0] & 0x80 else 3
    target = int.from_bytes(data[2:2+n], "big")
    pos = 2+n
    out = bytearray()
    while pos < len(data):
        c = data[pos]
        pos += 1
        if c < 0x80:
            b = data[pos]; pos += 1
            plain = c & 3
            copy = ((c & 0x1c) >> 2) + 3
            offset = ((c & 0x60) << 3) + b + 1
        elif c < 0xc0:
            b, d = data[pos:pos+2]; pos += 2
            plain = (b >> 6) & 3
            copy = (c & 0x3f) + 4
            offset = ((b & 0x3f) << 8) + d + 1
        elif c < 0xe0:
            b, d, e = data[pos:pos+3]; pos += 3
            plain = c & 3
            copy = ((c & 0x0c) << 6) + e + 5
            offset = ((c & 0x10) << 12) + (b << 8) + d + 1
        elif c < 0xfc:
            plain = ((c & 0x1f) << 2) + 4
            copy = 0
            offset = 0
        else:
            plain = c & 3
            copy = 0
            offset = 0
        out.extend(data[pos:pos+plain]); pos += plain
        if copy:
            if offset > len(out):
                raise ValueError("Invalid QFS offset")
            for _ in range(copy):
                out.append(out[-offset])
        if c >= 0xfc:
            break
    if len(out) != target:
        raise ValueError(f"QFS size mismatch {len(out)} != {target}")
    return bytes(out)


def read_resource(path, entry, raw_keys=False):
    with open(path, "rb") as f:
        f.seek(entry[3])
        data = f.read(entry[4])
    if entry[6] & 0xffff == 0xffff:
        data = qfs_decompress(data)
    if len(data) != entry[5]:
        raise ValueError("Resource size mismatch")
    if not raw_keys and entry[0] == 0x02D5DF13 and os.path.abspath(path) in _LEGACY_PATHS:
        data = _legacy_graph(data)
    return data


def _legacy_graph(data):
    """Animation graphs of pre-0.39 packages reference clips and graphs by the old name hashes."""
    import numpy as np
    h64, m56 = _legacy_keys()
    mask = 0x00FFFFFFFFFFFFFF
    full = np.array(sorted(h64), dtype=np.uint64)
    low = np.array(sorted(m56), dtype=np.uint64)
    out = bytearray(data)
    for shift in range(8):
        n = (len(data) - shift) // 8
        if n <= 0:
            continue
        words = np.frombuffer(data, dtype='<u8', count=n, offset=shift)
        hit = np.isin(words, full) | np.isin(words & np.uint64(mask), low)
        for i in np.nonzero(hit)[0]:
            w = int(words[i])
            new = h64[w] if w in h64 else (w & ~mask & 0xFFFFFFFFFFFFFFFF) | m56[w & mask]
            struct.pack_into('<Q', out, shift + 8 * int(i), new)
    # 32-bit hashes of renamed identifiers (actor, parameter names): aligned fields only.
    h32 = _legacy_keys32()
    words = np.frombuffer(bytes(out), dtype='<u4', count=len(out) // 4)
    for i in np.nonzero(np.isin(words, np.array(sorted(h32), dtype=np.uint32)))[0]:
        struct.pack_into('<I', out, 4 * int(i), h32[int(words[i])])
    return bytes(out)


_LEGACY32 = None


def _legacy_keys32():
    global _LEGACY32
    if _LEGACY32 is None:
        raw = open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '.project',
                                'legacy_keys32_0390.bin'), 'rb').read()
        _, n = struct.unpack_from('<4sI', raw, 0)
        _LEGACY32 = dict(struct.iter_unpack('<II', raw[8:8 + 8 * n]))
    return _LEGACY32


def read_namemap(path, entries):
    names = {}
    for e in entries:
        if e[0] != 0x0166038c:
            continue
        data = read_resource(path, e)
        version, count = struct.unpack_from("<II", data)
        if version != 1:
            raise ValueError("Unexpected NMAP version")
        pos = 8
        for _ in range(count):
            instance, length = struct.unpack_from("<QI", data, pos)
            pos += 12
            name = data[pos:pos+length].decode("utf-8", errors="replace")
            pos += length
            names[instance] = name
    return names


if __name__ == "__main__":
    import sys
    for path in sys.argv[1:]:
        entries = read_index(path)
        print(path, len(entries), Counter(f"{e[0]:08X}" for e in entries).most_common(15))
