"""Independent reference for the five pinned key vectors in KeyedRandomTests.

Copied with the keyed random source from new-tellus, where these vectors were first pinned.
Uses numpy's Philox (4x64, 10 rounds) and hashlib, not the C# code, so the vectors
check the keying scheme end to end:

    stream id = first 8 bytes, little-endian, of SHA-256(UTF-8 stream name)
    Philox key     = (seed, stream id)
    Philox counter = (entity, tick, index, 0)

numpy increments the counter before generating, so the counter passed in is one less.
Run:  py tools/gen_key_vectors.py
"""
import hashlib
import struct

import numpy as np

M64 = (1 << 64) - 1

VECTORS = [
    (0x0000000000000000, "mesh.jitter", 0, 0, 0),
    (0x0000000000000001, "climate.noise", 19361, 0, 0),
    (20261109, "carbon.degassing", 12345, 1_000_000, 7),
    (0xFFFFFFFFFFFFFFFF, "biosphere.seeding", 309761, 0xFFFFFFFF, 3),
    (0x0123456789ABCDEF, "", 1, 2, 3),
]


def stream_id(name: str) -> int:
    return struct.unpack("<Q", hashlib.sha256(name.encode("utf-8")).digest()[:8])[0]


def philox(counter, key):
    c = list(counter)
    for i in range(4):  # subtract one with borrow
        if c[i] == 0:
            c[i] = M64
        else:
            c[i] -= 1
            break
    bg = np.random.Philox(counter=np.array(c, dtype=np.uint64), key=np.array(key, dtype=np.uint64))
    return [int(x) for x in bg.random_raw(4)]


if __name__ == "__main__":
    for seed, name, entity, tick, index in VECTORS:
        sid = stream_id(name)
        out = philox([entity, tick, index, 0], [seed, sid])
        print(f'{{ 0x{seed:016X}UL, "{name}", {entity}UL, {tick}UL, {index}UL, '
              f'0x{sid:016X}UL, [{", ".join(f"0x{x:016X}UL" for x in out)}] }},')
