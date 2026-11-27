import struct, glob, sys
src, dst, fps = sys.argv[1], sys.argv[2], int(sys.argv[3])
fs = sorted(glob.glob(src + '/f*.jpg'))
blobs = [open(f, 'rb').read() for f in fs]
with open(dst, 'wb') as o:
    o.write(b'SLSP'); o.write(struct.pack('<iii', len(blobs), fps, 900))
    for b in blobs: o.write(struct.pack('<i', len(b)))
    for b in blobs: o.write(b)
print(len(blobs), 'frames', sum(map(len, blobs)) / 1e6, 'MB')
