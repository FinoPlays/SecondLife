# Vorschauvideo: Fenster 1200x770 (gerendert in 1,5-facher Groesse wie bei 150 % Skalierung), Schrift wie in WPF
import numpy as np, math, os, glob, subprocess
HERE = os.path.dirname(os.path.abspath(__file__))
from PIL import Image, ImageDraw, ImageFont
SC = 1.5; W, H = int(1200*SC), int(770*SC); FPS = 40
BGC = (0x0A, 0x16, 0x20); MENU = (0x14, 0x18, 0x1F)
frames = sorted(glob.glob(os.path.join(HERE, 'jpg', 'f*.jpg')))
fx, fy = (W - 900)//2, (H - 900)//2
ft = ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf', int(38*SC))
fg = ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf', int(15*SC))
def clamp(x): return max(0., min(1., x))
def e_out3(u): return 1-(1-u)**3
os.makedirs(os.path.join(HERE, 'preview'), exist_ok=True)
T = 4.9
for i in range(int(T*FPS)):
    t = i / FPS
    k = min(int(t*40), len(frames)-1)
    im = Image.new('RGB', (W, H), BGC); im.paste(Image.open(frames[k]), (fx, fy))
    d = ImageDraw.Draw(im, 'RGBA')
    a = e_out3(clamp((t-3.35)/0.45)); dy = (1-e_out3(clamp((t-3.35)/0.5)))*16*SC
    if a > 0: d.text((W/2, fy + 422*SC + dy), 'Second Life', font=ft, fill=(255,255,255,int(255*a)), anchor='mt')
    a2 = e_out3(clamp((t-3.57)/0.45))
    if a2 > 0: d.text((W/2, fy + 476*SC), 'Second Lap   ·   Second Skin', font=fg, fill=(0x8F,0xE8,0xBD,int(255*a2)), anchor='mt')
    if t >= 4.35:
        u = clamp((t-4.35)/0.38); op = 1-u*u; s = 1+0.05*e_out3(u)
        w, h = int(W*s), int(H*s)
        z = im.resize((w, h), Image.LANCZOS).crop(((w-W)//2, (h-H)//2, (w-W)//2+W, (h-H)//2+H))
        im = Image.blend(Image.new('RGB', (W, H), MENU), z, op)
    im.resize((1200, 770), Image.LANCZOS).save(os.path.join(HERE, 'preview', f'p{i:03d}.png'))
subprocess.run(['ffmpeg','-y','-loglevel','error','-framerate','40','-i',os.path.join(HERE, 'preview', 'p%03d.png'),'-c:v','libx264','-preset','veryfast','-crf','16','-pix_fmt','yuv420p',os.path.join(HERE, 'splash-preview.mp4')], check=True)
print('ok')
