"""Check that two builds of Elanvr_OpenForBusiness.dll are the same program (23/12/2026).

    python tools/compare_dll.py a.dll b.dll

csc 3.5 is not deterministic: every build differs in three places, all random per build:
- the PE header timestamp (4 bytes at e_lfanew + 8);
- the module version id (MVID, a 16-byte GUID in the #GUID heap);
- the GUID in the name of the compiler's `<PrivateImplementationDetails>{...}` class (38 characters).
Those are blanked in both files and the rest must be byte-identical. Exit 0 = same program.
"""
import re
import struct
import sys


def normalise(raw):
    b = bytearray(raw)
    pe = struct.unpack_from('<I', b, 0x3C)[0]
    b[pe + 8:pe + 12] = b'\0' * 4
    for m in re.finditer(rb'<PrivateImplementationDetails>\{[0-9A-F-]{36}\}', bytes(b)):
        s = m.start() + len(b'<PrivateImplementationDetails>')
        b[s:m.end()] = b'\0' * (m.end() - s)
    # #GUID heap: locate the metadata root (BSJB) and its stream headers.
    root = bytes(b).index(b'BSJB')
    vlen = struct.unpack_from('<I', b, root + 12)[0]
    p = root + 16 + vlen + 2
    streams = struct.unpack_from('<H', b, p)[0]
    p += 2
    for _ in range(streams):
        off, size = struct.unpack_from('<II', b, p)
        name_end = b.index(0, p + 8)
        name = bytes(b[p + 8:name_end])
        p = (name_end + 4) & ~3
        if name == b'#GUID':
            b[root + off:root + off + size] = b'\0' * size
    return bytes(b)


def main(a, b):
    x, y = open(a, 'rb').read(), open(b, 'rb').read()
    if x == y:
        print('identical bytes')
        return 0
    if len(x) != len(y):
        print('different size:', len(x), len(y))
        return 1
    nx, ny = normalise(x), normalise(y)
    diff = [i for i in range(len(nx)) if nx[i] != ny[i]]
    print('same program (only timestamp / MVID / private-details GUID differ)' if not diff else
          'DIFFERENT: %d bytes, first at %d' % (len(diff), diff[0]))
    return 1 if diff else 0


if __name__ == '__main__':
    sys.exit(main(*sys.argv[1:3]))
