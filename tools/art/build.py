"""Build or verify the private static review atlases. Run from any directory."""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

from designs import LOOKS
from portraits import portrait, face_gear, MOODS
from turns import frame, FACES

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'game/assets/studies'
DOC=ROOT/'docs/m05'
CAST={e['id']:e for e in json.loads((ROOT/'spec/v3/data/characters.json').read_text())}
META=ROOT/'game/data/art_studies.json'
CLIPS={'idle':[4,6], 'walk':[6,10], 'run':[6,14], 'attack':[8,12],
       'cast':[6,12], 'hurt':[3,12], 'defeat':[6,10]}
NOTES={
    'rimuru_slime':'Check translucency, eyes and lower rim in the first cave.',
    'rimuru_human':'After Shizu only. Confirm hair length, scarf, coat and mask option.',
    'veldora':'Sealed dragon only. Verify horn sweep, wings and chamber scale.',
    'shizu':'Verify mask markings, scar, cloak, sword and handedness.',
    'ranga':'Verify forehead crest, horn count and fur pattern after naming.',
    'gobta':'Check early proportions, ears and first travel outfit.',
    'rigurd':'Check elder posture versus the named chief, beard and stature.',
    'benimaru':'Verify paired horn colour and sword side before and after naming.',
    'shuna':'Check horn placement, fringe, sleeve pattern and sash.',
    'shion':'Confirm forehead horn, hairstyle and greatsword proportions.',
    'souei':'Confirm asymmetric horn, forelock, scarf and blade placement.',
    'hakurou':'Confirm facial hair, age, horns and sword placement.',
    'kurobe':'Verify build, horn colour, work clothes and hammer.',
    'kaijin':'Check stocky proportions, beard colour and smith apron.',
    'gazel':'Verify armour, beard, crown details and cape fasteners.',
    'gabiru':'Verify fins, tail, scales, spear and stance.',
    'treyni':'Verify leaf arrangement, hair length and dress.',
    'gelmud':'Verify identity, mask markings, robe and early colour scheme.',
    'geld_orc':'Separate lord from disaster. Check size, tusks, helm and cleaver.',
    'geld_successor':'Successor only. Verify armour, shield and naming timeline.',
    'ifrit':'Check crest, flame silhouette, skin and horn shape.'}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sheets():
    layers={k:Image.new('RGBA',size) for k,size in {
        'turns':(640,sum(d.height for d in LOOKS)), 'equipment':(640,sum(d.height for d in LOOKS)),
        'portraits':(640,128*len(LOOKS)), 'masks':(128,128*len(LOOKS))}.items()}
    rows=[]
    y=0
    for i,d in enumerate(LOOKS):
        poses=[frame(d,n) for n in range(4)]
        gear=[frame(d,n,True) for n in range(4)]
        heads=[portrait(d,n) for n in range(5)]
        mask=face_gear(d)
        for group in (poses,heads):
            require(len({img.tobytes() for img in group})==len(group), d.key+' duplicate view')
        for n,(base,kit) in enumerate(zip(poses,gear)):
            composite=Image.alpha_composite(base,kit)
            for img in (base,composite):
                x,_,r,bottom=img.getbbox()
                require(x>0 and r<d.width and bottom==d.height-1,d.key+' clipped or wrong baseline')
            layers['turns'].paste(base,(n*d.width,y))
            layers['equipment'].paste(kit,(n*d.width,y))
        for n,head in enumerate(heads):
            layers['portraits'].paste(head,(n*128,i*128))
        layers['masks'].paste(mask,(0,i*128))
        colors=set()
        for img in poses+gear+heads+[mask]:
            for _,rgba in img.getcolors():
                require(rgba[3] in (0,255),d.key+' partial alpha')
                if rgba[3]:
                    colors.add(bytes(rgba[:3]).hex())
        require(12<=len(colors)<=24 and colors.issubset(d.palette), d.key+' palette')
        rows.append(dict(id=d.key,actor=d.actor,stage=d.stage,revision=1,approval='pending',
                         frame=[d.width,d.height],pivot=[d.width//2,d.height],y=y,portrait_y=i*128,
                         gear=d.gear,mask=bool(mask.getbbox()),palette=list(dict.fromkeys(c for c in d.palette if c in colors))))
        y+=d.height
    require(set(CAST)=={r['actor'] for r in rows},'Incomplete cast')
    require(len(set(r['id'] for r in rows))==len(rows),'Duplicate study')
    meta=dict(version=1,facings=FACES,expressions=MOODS,clips=CLIPS,attack_active=[2,3],studies=rows)
    return layers,meta


def board(layers,meta):
    # Side-by-side review proof. Native pixels at integer zoom only.
    canvas=Image.new('RGB',(1440,120+5*268),'#081526')
    draw=ImageDraw.Draw(canvas)
    font=ImageFont.load_default
    draw.text((30,21),'TEMPEST ORIGINS    /    CHARACTER STUDIES',font=font(32),fill='#effafa')
    draw.text((32,67),'LUCIDFORGE STUDIOS      /      M05      /      REVISION 01      /      PRIVATE REVIEW',font=font(17),fill='#81eddb')
    for i,row in enumerate(meta['studies']):
        x,y=26+i%6*233,111+i//6*268
        draw.rectangle((x,y,x+220,y+254),fill='#14283e')
        draw.rectangle((x,y,x+220,y+160),fill='#20394f')
        head=layers['portraits'].crop((0,i*128,128,i*128+128))
        w,h=row['frame']
        sprite=Image.alpha_composite(layers['turns'].crop((0,row['y'],w,row['y']+h)),
                                     layers['equipment'].crop((0,row['y'],w,row['y']+h)))
        if row['actor'] in ('shizu','gelmud'):
            head.alpha_composite(layers['masks'].crop((0,i*128,128,i*128+128)))
        canvas.paste(head,(x+2,y+33),head)
        scale=min(3,90//w,145//h) or min(90/w,145/h)
        sprite=sprite.resize((round(w*scale),round(h*scale)),Image.Resampling.NEAREST)
        canvas.paste(sprite,(x+175-sprite.width//2,y+155-sprite.height),sprite)
        title=CAST[row['actor']]['name'].replace(' — ',' / ')
        if row['id']=='geld_orc_lord':
            title='Orc Lord Geld'
        draw.text((x+12,y+171),title,font=font(18),fill='#f8fcff')
        draw.text((x+12,y+198),row['stage'].replace('_',' ').upper(),font=font(14),fill='#ffda8c')
        for j,c in enumerate(row['palette']):
            draw.rectangle((x+12+8*j,y+229,x+18+8*j,y+237),fill='#'+c)
    x,y=1198,1220
    for j,line in enumerate(['REVIEW KEY','21 character briefs','29 stage studies','116 directional views','145 expression frames','','Canon check pending','Owner review pending']):
        draw.text((x,y+j*25),line,font=font(17),fill='#ffda8c' if j==0 else '#90bfce')
    canvas.save(DOC/'lineup.png')


def main(check):
    layers,meta=sheets()
    encoded=json.dumps(meta,indent=2,ensure_ascii=False)+'\n'
    for key,atlas in layers.items():
        path=OUT/(key+'.png')
        if check:
            with Image.open(path) as src:
                require(src.mode=='RGBA' and src.size==atlas.size and src.tobytes()==atlas.tobytes(),key+' drift')
        else:
            atlas.save(path)
    if check:
        require(META.read_text()==encoded,'Metadata drift')
    else:
        META.write_text(encoded)
        board(layers,meta)
    print(f"{len(CAST)} briefs, {len(LOOKS)} stages, {len(LOOKS)*4} facings, {len(LOOKS)*5} portraits")
    print("Passed native bounds, foot line, binary alpha, palette, uniqueness and roster checks")


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--check',action='store_true')
    main(parser.parse_args().check)
