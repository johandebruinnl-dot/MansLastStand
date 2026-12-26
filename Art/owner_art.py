"""owner_art.py    The owner's own pictures of the peoples (Art/owner/<people>.webp) become what the game shows:
face_<people>.png  the head, 512 x 512, for lists and small windows      art_<people>.jpg  the whole picture, for meeting them
They come from the owner's Alien Species Atlas, Volume 1 (twenty species). Another picture: put it in Art/owner, add it to HEAD
(middle of the face and the width of the square, in pixels of the picture), and run this file. faces.sh leaves these peoples alone."""
import os, sys
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, 'owner'); OUT = os.path.join(HERE, '..', 'Game', 'Assets', 'Game', 'Resources', 'Textures')
HEAD = {'lumen': (560, 205, 400), 'drovane': (570, 200, 400), 'ishari': (540, 185, 350), 'kithrik': (658, 195, 370), 'nommari': (527, 205, 380),
        'tamarin': (500, 190, 430), 'ulumi': (470, 200, 500), 'sehrin': (600, 190, 430), 'ghorl': (545, 210, 470), 'rootmind': (567, 250, 580),
        'oolan': (520, 185, 400), 'ommi': (560, 270, 540), 'sarrakh': (640, 290, 330), 'aum': (830, 230, 500), 'corvane': (545, 480, 680),
        'ilyxi': (545, 420, 800), 'tikankar': (610, 190, 380), 'vaskar': (545, 190, 420), 'hurrim': (490, 190, 400), 'zefir': (530, 330, 900)}
if __name__ == '__main__':
    for who, (x, y, w) in HEAD.items():
        im = Image.open(os.path.join(SRC, who + '.webp')).convert('RGB'); h = w // 2; x0 = max(0, min(im.width - w, x - h)); y0 = max(0, min(im.height - w, y - h))
        im.crop((x0, y0, x0 + w, y0 + w)).resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, f'face_{who}.png'))
        im.resize((1024, 2048), Image.LANCZOS).save(os.path.join(OUT, f'art_{who}.jpg'), quality=94, subsampling=0); print(who, im.size)  # powers of two, or Unity cannot compress it
