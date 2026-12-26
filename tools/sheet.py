"""sheet.py out.jpg width file...   puts pictures under each other in two columns"""
import sys
from PIL import Image
o, w, f = sys.argv[1], int(sys.argv[2]), sys.argv[3:]; i = [Image.open(x).convert('RGB') for x in f]; h = int(w * i[0].height / i[0].width); c = 2 if len(i) > 1 else 1; s = Image.new('RGB', (w * c, h * ((len(i) + c - 1) // c)))
for k, x in enumerate(i): s.paste(x.resize((w, h), Image.LANCZOS), (k % c * w, k // c * h))
s.save(o, quality=88)
