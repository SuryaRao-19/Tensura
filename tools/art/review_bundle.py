"""Create the offline art review kit from the same checked sheets as the gallery."""
import csv
from io import BytesIO
import json
from zipfile import ZipFile, ZIP_DEFLATED, ZipInfo

from PIL import Image, ImageDraw, ImageFont
from build import DOC, ROOT, main, sheets
from pack import REVIEWS, verify


def proof(row, parts, meta):
    page = Image.new('RGB', (800, 504), '#081526')
    draw = ImageDraw.Draw(page)

    def label(x, y, text, size=16, color='#96decf'):
        draw.text((x, y), text, font=ImageFont.load_default(size=size), fill=color)

    label(24, 18, row['id'].replace('_', ' ').upper(), 22, '#effafa')
    label(575, 22, 'M05   /   PRIVATE REVIEW', 15, '#ffda8c')
    w, h = row['frame']
    scale = min(172 // w, 176 // h)
    for i, direction in enumerate(meta['facings']):
        x = 24 + 190*i
        draw.rectangle((x, 65, x+179, 250), fill='#20394f')
        pose = parts['equipped'].crop((i*w, 0, (i+1)*w, h))
        pose = pose.resize((w*scale, h*scale), Image.Resampling.NEAREST)
        page.paste(pose, (x+90-pose.width//2, 247-pose.height), pose)
        label(x, 258, direction)
    for i, mood in enumerate(meta['expressions']):
        x = 24 + 156*i
        draw.rectangle((x, 296, x+127, 423), fill='#20394f')
        head = parts['portraits'].crop((128*i, 0, 128*(i+1), 128))
        page.paste(head, (x, 296), head)
        label(x, 431, mood)
    label(24, 470, f'{w} x {h}    /    {scale}x    /    R{row["revision"]:02}', 15, '#ffda8c')
    for i, color in enumerate(row['palette']):
        draw.rectangle((306+19*i, 470, 322+19*i, 486), fill='#'+color)
    return page


def bundle():
    main(check=True)
    layers, meta = sheets()
    with REVIEWS.open() as stream:
        verify(meta, {r['study']: r for r in csv.DictReader(stream)})
    archive = ROOT/'builds/TempestOrigins-M05-Art.zip'
    archive.parent.mkdir(exist_ok=True)
    with ZipFile(archive, 'w') as out:
        def add(name, data):
            out.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED)

        add('README.txt', """Tempest Origins | LucidForge Studios | Private M05 review only
Start with lineup.png, then open review.png inside each stage folder.
Compare both profiles, back, face, equipment and silhouette before animation.
Base and equipment share the same pivot. Equipped shows them together.
Portrait masks, where present, overlay each unmasked 128 px portrait.
See study.json for strip order and reviews.csv for open questions.
Canon, owner review and distribution rights remain pending.
""")
        for file in (DOC/'lineup.png', REVIEWS):
            add(file.name, file.read_bytes())
        for row in meta['studies']:
            w, h = row['frame']
            y, py = row['y'], row['portrait_y']
            region = (0, y, w*4, y+h)
            parts = {'base': layers['turns'].crop(region),
                     'equipment': layers['equipment'].crop(region),
                     'portraits': layers['portraits'].crop((0, py, 640, py+128))}
            parts['equipped'] = Image.alpha_composite(parts['base'], parts['equipment'])
            if row['mask']:
                parts['mask'] = layers['masks'].crop((0, py, 128, py+128))
            parts['review'] = proof(row, parts, meta)
            folder = row['id']+'/'
            for name, img in parts.items():
                buf = BytesIO()
                img.save(buf, format='PNG')
                add(folder+name+'.png', buf.getvalue())
            local = {k: v for k, v in row.items() if k not in ('y', 'portrait_y')}
            local.update(facings=meta['facings'], expressions=meta['expressions'], portrait=[128,128])
            add(folder+'study.json', json.dumps(local, indent=2)+'\n')
    print(archive)


if __name__ == '__main__':
    bundle()
