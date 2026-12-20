"""Gate animation assembly on the exact reviewed stage. Static proofs remain separate."""
import argparse
import csv
from hashlib import sha256
import json
from pathlib import Path
import tempfile

from PIL import Image
from build import CAST, CLIPS, DOC, FACES, META, NOTES, OUT, require

REVIEWS=DOC/'reviews.csv'


def digest(row):
    signature=sha256(json.dumps(row,sort_keys=True).encode())
    for name in ('turns','equipment','portraits','masks'):
        with Image.open(OUT/(name+'.png')) as atlas:
            y,h=(row['y'],row['frame'][1]) if name in ('turns','equipment') else (row['portrait_y'],128)
            signature.update(atlas.crop((0,y,atlas.width,y+h)).tobytes())
    return signature.hexdigest()


def start_review(meta):
    # Exclusive creation prevents regeneration from erasing the owner's decisions.
    with REVIEWS.open('x',newline='') as stream:
        writer=csv.writer(stream,lineterminator='\n')
        writer.writerow(['study','revision','brief','chapter','candidate_url','episode_time','check',
                         'owner_review','rights','sha256'])
        for row in meta['studies']:
            brief=CAST[row['actor']]
            writer.writerow([row['id'],row['revision'],row['actor'],brief['first_chapter'],brief['reference'],
                             'pending',NOTES[row['actor']],'pending','private only',digest(row)])


def authorize(row,review):
    require(review['study']==row['id'] and int(review['revision'])==row['revision'] and
            review['sha256']==digest(row),'Turnaround changed since review')
    require(review['owner_review']=='approved','Owner turnaround review pending')


def pack(row,source,output):
    w,h=row['frame']
    atlas=Image.new('RGBA',(w*8,h*len(CLIPS)*4))
    meta=dict(study=row['id'],revision=row['revision'],pivot=row['pivot'],frame=[w,h],
              facings=FACES,clips={})
    allowed=set(row['palette'])
    for index,(clip,(count,fps)) in enumerate(CLIPS.items()):
        spec=dict(first_row=index*4,frames=count,fps=fps,loop=clip in ('idle','walk','run'))
        if clip=='attack':
            spec['active_inclusive']=[2,3]
        meta['clips'][clip]=spec
        for face,view in enumerate(FACES):
            folder=source/clip/view.lower()
            require({p.name for p in folder.glob('*.png')}=={f'{n:02}.png' for n in range(count)},
                    f'Unexpected frame set in {folder}')
            for n in range(count):
                with Image.open(folder/f'{n:02}.png') as image:
                    require(image.size==(w,h) and image.mode=='RGBA','Incorrect dimensions or channels')
                    colors=image.getcolors(256)
                    require(colors and all(c[3]==0 or (c[3]==255 and bytes(c[:3]).hex() in allowed)
                                           for _,c in colors),'Off-palette or partial alpha')
                    require(image.getbbox() and image.getchannel('A').getextrema()[0]==0,'Empty or opaque frame')
                    atlas.paste(image,(n*w,(index*4+face)*h))
    output.mkdir(parents=True,exist_ok=True)
    atlas.save(output/(row['id']+'.png'))
    (output/(row['id']+'.json')).write_text(json.dumps(meta,indent=2)+'\n')


def verify(meta,reviews):
    require(len(reviews)==len(meta['studies']),'Stage count drift')
    for row in meta['studies']:
        record=reviews[row['id']]
        require(record['sha256']==digest(row) and record['brief']==row['actor'] and
                record['candidate_url']==CAST[row['actor']]['reference'],row['id']+' changed')
        if record['owner_review']=='pending':
            try:
                authorize(row,record)
            except ValueError as ex:
                require(str(ex)=='Owner turnaround review pending','Unexpected gate failure')
            else:
                raise RuntimeError('Pending review bypassed')
    # Neutral geometric calibration tiles exercise the packer without posing a character.
    with tempfile.TemporaryDirectory() as tmp:
        base=Path(tmp)
        fixture=dict(frame=[16,16],pivot=[8,16],id='calibration',revision=0,palette=['ccffee'])
        for clip,(count,_) in CLIPS.items():
            for face,view in enumerate(FACES):
                folder=base/clip/view.lower()
                folder.mkdir(parents=True)
                for i in range(count):
                    image=Image.new('RGBA',(16,16))
                    image.putpixel((i,face),(204,255,238,255))
                    image.save(folder/f'{i:02}.png')
        pack(fixture,base,base)
        with Image.open(base/'calibration.png') as atlas:
            require(atlas.size==(128,448),'Wrong atlas size')
            for k,(clip,(count,_)) in enumerate(CLIPS.items()):
                for face in range(4):
                    for i in range(count):
                        require(atlas.getpixel((17*i,(k*4+face)*16+face))[3]==255,'Frame misaligned')
        for bad in [Image.new('RGBA',(16,16),'#ccffee88'),Image.new('RGBA',(14,16)),Image.new('RGBA',(16,16),'red')]:
            bad.save(base/'idle/front/00.png')
            try:
                pack(fixture,base,base)
            except ValueError:
                continue
            raise RuntimeError('Bad fixture accepted')
    print('Stage hashes, approval gates, 156 calibration cells and three rejection cases passed')


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--start-review',action='store_true')
    parser.add_argument('--check',action='store_true')
    parser.add_argument('--stage')
    parser.add_argument('--source',type=Path)
    parser.add_argument('--output',type=Path)
    args=parser.parse_args()
    meta=json.loads(META.read_text())
    if args.start_review:
        start_review(meta)
    with REVIEWS.open() as stream:
        reviews={r['study']:r for r in csv.DictReader(stream)}
    if args.check:
        verify(meta,reviews)
    elif args.stage and args.source and args.output:
        row=next(r for r in meta['studies'] if r['id']==args.stage)
        authorize(row,reviews[args.stage])
        pack(row,args.source,args.output)
    elif not args.start_review:
        parser.error('Supply --check or --stage, --source and --output')


if __name__=='__main__':
    main()
