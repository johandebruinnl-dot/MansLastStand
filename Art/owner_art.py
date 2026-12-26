"""owner_art.py    The owner's own pictures of the peoples (Art/owner/<people>.webp) become what the game shows:
face_<people>.png  the head, 512 x 512, for lists and small windows      art_<people>.jpg  the whole picture, for meeting them
Another picture: put it in Art/owner, add a line to HEAD (middle of the face and the width of the square, in pixels of the picture),
put "art": true at that people in peoples.json, and run this file. faces.sh leaves these peoples alone."""
import os, sys
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, 'owner'); OUT = os.path.join(HERE, '..', 'Game', 'Assets', 'Game', 'Resources', 'Textures')
HEAD = {'lumen': (560, 205, 400), 'drovane': (570, 200, 400), 'ishari': (540, 185, 350), 'kithrik': (658, 195, 370), 'nommari': (527, 205, 380)}
if __name__ == '__main__':
    for who, (x, y, w) in HEAD.items():
        im = Image.open(os.path.join(SRC, who + '.webp')).convert('RGB'); h = w // 2; x0 = max(0, min(im.width - w, x - h)); y0 = max(0, min(im.height - w, y - h))
        im.crop((x0, y0, x0 + w, y0 + w)).resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, f'face_{who}.png'))
        W, H = im.width // 4 * 4, im.height // 4 * 4; im.crop((0, 0, W, H)).save(os.path.join(OUT, f'art_{who}.jpg'), quality=93, subsampling=0); print(who, W, H)
