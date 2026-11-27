# Einzelbilder (PNG) -> JPEG fuer splash.bin. Aufruf: python to_jpg.py frames jpg
import glob, os, sys
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
for f in sorted(glob.glob(os.path.join(src, 'f*.png'))):
    Image.open(f).convert('RGB').save(os.path.join(dst, os.path.basename(f)[:-4] + '.jpg'), quality=90, subsampling=0, optimize=True)
