"""Pack original regional boss keyframes into Unity atlases.

Run with Python 3, Pillow, numpy and scipy. Keep the generated source PNGs
outside Assets so Unity only imports the production sheets.
"""
import argparse
import hashlib
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'BossReview/Keyframes'
OUT = ROOT / 'Assets/Resources/Bosses'
CELL = 192
GROUND = round(.81 * CELL)
# Each entry in a source row is one connected character. Some sheets include
# additional walk poses. Overrides describe the reviewed pose order, zero-based.
ORDER = {
    20: [range(4), [0,2,3,4], range(5), range(5)],
    23: [range(4), [1,2,3,4], range(5), range(5)],
    34: [range(4), [1,2,3,4], range(5), range(5)],
}


def unpack(boss):
    im = Image.open(SOURCE / f'Boss{boss}.png').convert('RGBA')
    alpha = np.asarray(im)[:, :, 3]
    labels, _ = ndimage.label(alpha >= 80, np.ones((3, 3), bool))
    boxes = ndimage.find_objects(labels)
    sizes = np.bincount(labels.ravel())
    rows = [[] for _ in range(4)]
    for k, (ys, xs) in enumerate(boxes, 1):
        if sizes[k] < im.width * im.height * .003:
            continue
        row = min(3, int(2 * (ys.start + ys.stop) / im.height))
        rows[row].append((xs.start, k))
    # Associate free-floating equipment, sparks and tail tips with the nearest
    # silhouette. Never let a fragment's bounding box pull in another actor.
    major = [k for row in rows for _,k in row]
    bodies = np.where(np.isin(labels, major), labels, 0)
    nearest = ndimage.distance_transform_edt(bodies == 0, return_indices=True, return_distances=False)
    owner = bodies[tuple(nearest)]
    lookup = np.arange(len(sizes))
    for k, bounds in enumerate(boxes, 1):
        if k in major or sizes[k] < 24:
            continue
        ids = owner[bounds][labels[bounds] == k]
        lookup[k] = np.bincount(ids).argmax()
    labels = lookup[labels]
    bounds = ndimage.find_objects(labels)
    frames = []
    for entries in rows:
        poses = []
        for _, k in sorted(entries):
            ys, xs = bounds[k-1]
            mask = ndimage.binary_dilation(labels[ys,xs] == k, iterations=2)
            tile = np.asarray(im)[ys,xs].copy()
            tile[~mask] = 0
            poses.append(Image.fromarray(tile))
        frames.append(poses)
    # On these sources the recoil ends row two and the fallen pose starts row three.
    if boss in (36,37,39,40):
        frames[1] = [frames[1][0], frames[1][1], frames[1][3], frames[2].pop(0)]
    if boss in (37,40):
        frames[2].extend(frames[3][:2])
        frames[3] = frames[3][2:]
    return frames


def pack(boss):
    rows = unpack(boss)
    if boss in ORDER:
        rows = [[r[n] for n in order] for r, order in zip(rows, ORDER[boss])]
    counts = [len(r) for r in rows]
    print(boss, counts)
    if counts[:2] != [4,4] or not all(3 <= n <= 6 for n in counts[2:]):
        raise ValueError(f'Check poses for {boss}')
    # Anchor by ground contact, keep one shared scale per direction so weapons
    # and magical effects never cause a size jump during a strike.
    def fit(group):
        poses = sum(group, [])
        return min(145/max(p.height for p in poses), 172/max(p.width for p in poses),
                   110/np.median([max(p.size) for p in poses]))
    side_scale = fit(rows[:2])
    def frame(row, col, dx=0, dy=0):
        source = rows[row][col]
        scale = side_scale if row < 2 else fit([rows[row]])
        size = tuple(round(n * scale) for n in source.size)
        sprite = source.resize(size, Image.Resampling.LANCZOS)
        x = (CELL - sprite.width)//2 + dx
        y = GROUND - sprite.height + dy
        assert x >= 2 and y >= 2 and x + size[0] <= CELL-2, (boss,row,col,size)
        canvas = Image.new('RGBA', (CELL, CELL))
        canvas.paste(sprite, (x,y))
        return canvas
    # Timed holds, windup and contact follow UnitController's 4-frame clock.
    side = [
        [frame(0,0), frame(0,0,0,-1), frame(0,0,0,-3), frame(0,0,0,-2)],
        [frame(0,0), frame(0,1,1,-4), frame(0,0,1,0), frame(0,1,-2,-2)],
        [frame(0,2,-2), frame(0,2,-5,-2), frame(0,3,5), frame(0,0,2)],
        [frame(1,0), frame(1,0,-2,-3), frame(1,1,1,-3), frame(1,1,2)],
    ]
    vertical = []
    for row in (2,3):
        # Two or three walking poses followed by a strike and a spell.
        steps = max(2, len(rows[row])-2)
        vertical.append([frame(row,0), frame(row,1,-1,-3),
                         frame(row,2%steps,0,-1), frame(row,0,1,-3)])
    for row in (2,3):
        vertical.append([frame(row,0), frame(row,-2,0,-3),
                         frame(row,-1,0,3 if row==3 else -4), frame(row,-2)])
    # Recoil, ground impact and stepped flicker out. No synthetic body warping.
    death = [frame(1,2,-3,-4), frame(1,2,-5,-1), frame(1,3,0,-2), frame(1,3)]
    for opacity in (220,160,95,35):
        fade = frame(1,3)
        fade.putalpha(fade.getchannel('A').point(lambda a: a * opacity // 255))
        death.append(fade)
    result = {}
    for suffix, sequence in [('',side),('Vertical',vertical),('Death',[death[:4],death[4:]])]:
        sheet = Image.new('RGBA',(CELL*4,CELL*len(sequence)))
        for j, row in enumerate(sequence):
            for i, sprite in enumerate(row):
                bounds = sprite.getbbox()
                assert bounds and min(bounds[:2]) >= 2 and max(bounds[2:]) <= CELL-2
                sheet.paste(sprite,(i*CELL,j*CELL))
        result[f'Boss{boss}{suffix}.png'] = sheet
    return result


def build(out):
    names = re.findall(r'new\("([^"]+)", "', (ROOT/'Assets/Scripts/BossFight.cs').read_text())[10:]
    assert len(names) == 30
    out.mkdir(exist_ok=True, parents=True)
    portraits = Image.new('RGBA',(384,320))
    review = Image.new('RGB',(1300,1320),'#0d1722')
    pen = ImageDraw.Draw(review)
    font = ImageFont.load_default(size=19)
    for i,name in enumerate(names):
        boss = i+11
        sheets = pack(boss)
        for file, image in sheets.items():
            image.save(out/file)
        hero = sheets[f'Boss{boss}.png'].crop((0,0,CELL,CELL))
        portrait = hero.crop(hero.getbbox())
        portrait.thumbnail((62,62),Image.Resampling.LANCZOS)
        portraits.paste(portrait,(i%6*64+(64-portrait.width)//2, i//6*64+(64-portrait.height)//2))
        x,y = i%5*260, i//5*220
        pen.rounded_rectangle((x+4,y+4,x+255,y+215),10,'#24364a')
        review.paste(hero,(x+34,y+7),hero)
        pen.text((x+130,y+191),name,fill='#ffe09c',anchor='mm',font=font)
    portraits.save(out/'Portraits.png')
    if out == OUT:
        review.save(ROOT/'BossReview/RegionalBosses.png')
        files = sorted(OUT.glob('*.png'))
        (ROOT/'BossArt.sha256').write_text(''.join(
            f'{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(ROOT)}\n' for p in files))
    else:
        review.save(out/'RegionalBosses.png')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out',type=Path,default=OUT)
    build(parser.parse_args().out)
