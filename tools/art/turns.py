"""Four native facings on a shared bottom-centre pivot. Gear is its own pass."""
from ink import Brush

FACES = ['Front','Left','Back','Right']


def figure(d,face,gear):
    cut=d.cut
    pig=cut=='boar'
    young=cut in ('tuft','elder')
    stout=cut in ('king','beard')
    y=7 if young else 4 if stout else 0
    k=d.height/48
    b=Brush(d,d.width,d.height,k,(k-1)*0.5,d.height-2-round(46*k))
    p,l,e,r=b.p,b.line,b.oval,b.box
    side=face%2
    back=face==2
    sign=1 if face==3 else -1
    x=16+sign*side
    half=5 if side else 11 if d.broad else 8
    if young: half-=1
    if pig: half = 8 if side else 12
    if cut=='flame':
        for dx in ([-10,8] if side else [-11,-6,6,11]):
            u=16+dx
            p(6,u-3,38,u-2,22,u-4,17,u,19,u+1,9,u+3,26,u+2,38,edge=5)
            p(8,u-1,34,u,20,u+2,27,u+2,37)
    left,right=16-half,15+half
    dress=cut in ('princess','leaf','veil','sage','elder')
    chest=22+y
    hips=34+y//2
    if gear:
        equipment(b,d,face,x,y,left,right)
        return b.img
    # Planted feet, trouser folds and coat tails.
    for foot in ([14,17] if side else [12,19]):
        r(0,foot-3,hips-3,foot+2,46)
        r(11,foot-2,hips,foot+1,42)
        r(12,foot-2,hips,foot-1,40)
        r(17,foot-2,42,foot+1,42)
        r(10,foot-2,44,foot+1,46)
        tip=foot+(3*sign if side else (-3 if foot<16 else 2))
        r(0,min(foot,tip)-1,45,max(foot,tip)+1,46)
        l(14,foot,45,tip,45)
    if dress or cut in ('bob','fall','sweep','king','spike'):
        p(10,left+2,chest+4,right-2,chest+4,right+1,41,18,40,16,37,12,41,left-1,42,edge=0)
        p(12,left+3,chest+4,right-2,chest+4,right,40,18,38,16,35,12,39,left,40)
        l(18,left,39,12,38,15,36)
    r(0,left,chest-2,right,hips+1)
    r(11,left+1,chest-1,right-1,hips)
    r(12,left+2,chest,right-3,hips-3)
    p(13,left+1,chest,left+5,chest+1,15,hips-5,left+2,hips-6)
    if not back and not side:
        if dress or d.stage=='ogre':
            p(13,left,chest,14,chest+2,right-2,hips-1,right,42,12,44,left,42,edge=10)
            l(18,right-1,chest,left+2,hips,w=2)
            l(12,17,hips+2,14,42)
        elif cut in ('chief','smith','beard','flame'):
            p(2,left+3,chest,16,chest+2,right-3,chest,20,hips-3,12,hips-3,edge=1)
            l(1,12,chest+4,16,chest+5,20,chest+4)
            l(17,left+4,chest-1,20,hips,w=2)
        else:
            l(10,16,chest,16,hips,w=2)
            for v in (chest+4,chest+7):
                r(18,15,v,16,v)
    r(10,left+1,hips-2,right-1,hips)
    r(17,left+1,hips-2,right-2,hips-2)
    if not (back or side):r(19,14,hips-2,16,hips-1)
    # Back cloak and overlaid sleeves.
    if back and cut not in ('tuft','chief','smith'):
        p(11,left,chest,16,chest+2,right,chest,right+1,38,17,40,left-1,38,edge=0)
        p(12,left+1,chest+2,right-1,chest+2,18,34,17,38,left+1,37)
        l(13,left+3,chest+4,left+2,34)
        l(18,left+1,37,17,39,right-1,37)
    arms=[16-sign] if side else [left,right]
    for a in arms:
        e(11,a-2,chest+1,a+2,hips+2,edge=0)
        r(12,a-1,chest+1,a+1,hips-3)
        e(13,a-3,chest-1,a+3,chest+5,edge=10)
        r(12,a-2,chest+3,a+2,chest+4)
        if d.broad or cut in ('fall','spike','lizard'):
            e(14,a-3,chest-1,a+3,chest+4,edge=0)
            l(16,a-2,chest+1,a+1,chest)
            l(18,a-2,chest+3,a+2,chest+3)
        r(17,a-2,hips-2,a+2,hips-1)
        r(18,a-1,hips-2,a,hips-2)
        r(1,a-1,hips,a+1,hips+1)
        r(3,a-1,hips,a,hips+1)
    if cut in ('sweep','bob','veil','ponytail','fall'):
        r(17,left,chest-2,right,chest+2)
        l(18,left,chest-1,x,chest+1,right,chest-1,w=2)
        l(19,left+2,chest-1,x,chest)
        if side:
            p(18,x-2*sign,chest,15-9*sign,chest+1,15-13*sign,chest+7,15-10*sign,chest+6,15-12*sign,chest+10,18-sign,chest+3,edge=17)
    if cut=='lizard':
        tip=16-sign*13 if side else 5
        p(5,16,32,16-sign*7,37,tip,39,tip+sign*4,42,16,39,edge=0)
        l(7,16,34,tip,39,w=2)
    if cut=='flame':
        for a in arms:
            p(8,a-3,34,a-2,27,a,31,a+3,24,a+3,33,a,39,edge=6)
            l(9,a,36,a+1,31)
        p(8,13,26,16,29,19,24,16,34,edge=6)
    if pig:
        for a in arms:
            e(10,a-3,19,a+3,27,edge=0)
            l(15,a-2,21,a+2,21)
            l(17,a-2,25,a+2,25)
        for n in (0,3,6):
            l(14,left+2,25+n,16,27+n,right-2,25+n)
    # Hair behind head.
    if d.long:
        if side or back:
            e(5,x-10,y+6,x+9,y+24,edge=0)
        if not side and not back:
            for a in (-1,1):
                l(5,x+a*8,12,x+a*9,27,w=3)
        if side:
            p(6,16,11+y,16-sign*8,10+y,16-sign*11,28+y,16-sign*5,25+y,16,30+y,edge=0)
    w=8 if side else 10 if d.broad else 9
    e(1,x-w,y+5,x+w-1,y+21,edge=0)
    e(3,x-w+2,y+7,x+w-3,y+20)
    if cut in ('tuft','chief','elder','leaf','lizard','boar') or d.stage=='ogre':
        for a in ([-sign] if side else [-1,1]):
            p(2,x+a*7,y+14,x+a*14,y+10,x+a*11,y+16,x+a*7,y+18,edge=0)
            l(1,x+a*9,y+15,x+a*12,y+12)
    if side:
        p(3,x+6*sign,y+12,x+9*sign,y+16,x+5*sign,y+18)
    if not back:
        for a in ([sign] if side else [-1,1]):
            u=x+a*(5 if side else 4)
            r(23,u-1,y+14,u+1,y+16)
            r(20,u-1,y+14,u,y+16)
            r(22,u,y+16,u,y+16)
            l(0,u-a,y+14,u+a*2,y+13)
            l(5,u-a,y+12,u+a*2,y+11)
            if d.stage=='ogre':r(23,u,y+18,u,y+19)
        if not side:l(1,x-1,y+18,x+1,y+18)
        if pig or cut=='lizard':
            u=x+side*sign*5
            e(2,u-4,y+15,u+4,y+19,edge=1)
            for a in (-1,1):r(0,u+a*2,y+17,u+a*2,y+18)
            if pig:
                for a in ([sign] if side else [-1,1]):
                    l(23,u+4*a,y+19,u+5*a,y+15)
        if cut in ('king','beard','elder','smith','sage'):
            u=x+side*sign*4
            p(6,x-7,y+15,u,y+19,x+7,y+15,u+5,y+22,u+1,y+25,u-5,y+22,edge=5)
            p(8,u-4,y+19,u,y+20,u+4,y+18,u,y+23)
    if back:
        e(6,x-w-1,y+6,x+w,y+22,edge=0)
        p(7,x-w,y+13,x+w-1,y+13,x+5,y+20,x+2,y+18,x-2,y+22,x-7,y+18)
        if d.long:
            p(6,x-10,13,x+9,13,x+10,31,x+6,28,x+3,35,x-4,32,x-8,36,x-10,31,edge=5)
            p(7,x-8,13,x+8,12,x+6,28,x+4,25,x+2,32,x-3,29,x-7,32)
            l(8,x-5,17,x-6,24)
    if pig:
        p(11,x-w,y+12,x-w,y+7,x-4,y+3,x+6,y+3,x+w,y+8,x+w,y+13,x,y+11,edge=0)
        l(14,x-w+1,10,x-5,5,x+4,5)
        p(18,x-3,3,x,1,x+3,3,x,12,edge=17)
        if d.stage=='disaster':
            for a in (-1,1):p(16,x+a*6,8,x+a*12,2,x+a*10,10,edge=14)
    else:
        # Crown and locks remain on separate sides of each profile.
        e(6,x-w-1,y+3,x+w,y+12,edge=0)
        e(7,x-w,y+4,x+w-1,y+11)
        p(8,x-w+1,y+9,x-4,y+5,x+3,y+4,x+7,y+6,x+1,y+6,x-4,y+9)
        l(9,x-6,y+8,x-3,y+7)
        if cut in ('spike','smith','king','sweep','flame','lizard'):
            p(6,x-w,y+12,x-13,y+6,x-7,y+7,x-10,y+2,x-2,y+5,x-1,y+1,x+3,y+5,x+10,y+1,x+8,y+6,x+12,y+5,x+w-1,y+12,x+3,y+9,x,y+12,x-3,y+9,edge=5)
            p(8,x-9,y+7,x-4,y+8,x-6,y+5,x+1,y+8,x+7,y+5,x+3,y+9,x-5,y+10)
            if cut in ('spike','sweep') and not back:
                p(7,x+6,7,x-4,17,x-2,12,x-7,14,x,7)
        if cut=='tuft':
            p(7,x-8,y+7,x-10,y+3,x-2,y+5,x,y+1,x+2,y+4,x+9,y+2,x+3,y+8,edge=5)
        if cut in ('chief','elder'):
            e(2,x-w,y+6,x+w-1,y+12)
            e(9,x-3,y+2,x+4,y+6,edge=5)
        if d.long and not back:
            for a in ([-sign] if side else [-1,1]):
                u=x+a*7
                p(7,u-a,y+9,u+a*3,y+9,u+a*3,y+21,u+a*5,y+27,u,y+23,edge=5)
                l(8,u+a,y+12,u+a,y+19)
            p(7,x-6,10,x+5,8,x+3,12,x+2,10,x-1,15,x,11,x-5,13)
        if side and not d.long:
            p(6,x-7*sign,y+8,x,y+8,x-sign,y+15,x-6*sign,y+19,x-8*sign,y+16,edge=5)
            l(7,x-6*sign,y+11,x-4*sign,y+14)
        if cut=='bob' and not back:
            p(17,10,20,16,22,21,20,21,25,17,28,10,25,edge=0)
            p(18,11,21,16,23,21,21,19,25,16,26,11,24)
            l(19,12,22,16,24,19,23)
        if cut=='ponytail':
            u=16-sign*6 if side else 10 if back else 7
            p(6,u-2,7,u+3,7,u+3,18,u,35,u-5,29,u-6,16,edge=5)
            l(8,u-2,10,u-4,23)
            r(18,u-2,8,u+2,9)
        if d.horns:
            for a in ([1] if d.horns=='single' else [-1,1]):
                u=x+(sign*5 if side else (a*2 if d.horns=='single' else a*6))
                tip=u+(sign if side else a)*(3 if d.stage=='ogre' else 1)
                if not back or d.horns!='single':
                    p(16 if d.horns=='pale' else 0,u-2,9,tip,0 if d.stage=='ogre' else 2,u+2,9,edge=15 if d.horns!='pale' else 5)
                    l(23 if d.horns=='pale' else 0,u,8,tip,3)
    if cut=='flame':
        for u in [8,14,21]:
            p(7,u-3,9,u-4,3,u,5,u+3,0,u+2,8,u,11)
            p(9,u-2,8,u+2,3,u,9)
    return b.img


def equipment(b,d,face,x,y,left,right):
    p,l,e,r=b.p,b.line,b.oval,b.box
    side=face%2
    back=face==2
    sign=1 if face==3 else -1
    kind=d.gear
    # A scabbard sits on the character's left. The far hip is occluded in profile.
    if kind in ('blade','katana','greatsword','cleaver','hammer','staff','spear') or d.actor=='shizu':
        h=8 if kind in ('staff','spear') else 23 if kind in ('greatsword','cleaver') else 28+y//2
        u=4 if back else 27 if not side else 16+sign*4
        v=2 if back else 29 if not side else 16-sign*10
        if kind in ('spear','staff'):
            l(0,u,6,u,45,w=3)
            l(18,u,8,u,44)
            p(16,u-2,11,u,2,u+2,11,u,14,edge=14)
            if kind=='staff':e(19,u-3,4,u+3,10,edge=17)
        elif kind=='hammer':
            v=max(4,min(v,27))
            l(17,u,27,v,42,w=2)
            r(0,v-3,38,v+3,43)
            r(14,v-2,39,v+2,42)
            l(16,v-2,39,v+2,39)
        else:
            v=max(4,min(v,27))
            weight=5 if kind in ('greatsword','cleaver') else 2
            l(0,u,h-4,v,44,w=weight+2)
            l(15,u,h,v,43,w=weight)
            l(23,u-1,h,v-1,43)
            l(18,u-3,h,u+3,h,w=2)
            l(17,u,h-4,u,h-1)
    if kind in ('mask','visor') and not back:
        u=x+side*sign*5
        w=3 if side else 7
        p(16,u-w,11,u,9,u+w,11,u+w,17,u,22,u-w,18,edge=14)
        p(23,u-w+1,12,u,10,u+w-1,12,u+1,19,u,20,u-w+1,17)
        for a in ([sign] if side else [-1,1]):
            l(0,u+a,15,u+a*(w-1),13,w=2)
            l(20,u+a*2,16,u+a*(w-1),17,u+a*2,19)
        l(18,u,10,u,13)
    if kind=='sash':
        r(17,left,31,right,34)
        l(18,left,32,right,32)
        p(18,15,34,21,33,23,43,19,41,edge=17)
    if kind=='cloak':
        for u in [left,right]:
            e(18,u-3,19,u+3,25,edge=17)
            l(19,u-2,21,u+1,20)
        l(18,left,24,16,28,right,24)
    if kind=='shield':
        u=7 if back else 24 if not side else 16
        p(14,u-6,25,u,23,u+6,25,u+5,37,u,43,u-5,37,edge=0)
        p(11,u-5,26,u,25,u+5,26,u+4,36,u,41,u-4,36,edge=18)
        p(18,u,27,u+3,32,u,37,u-3,32)
    if kind=='bloom':
        u=x-6 if not back else x+6
        for dx,dy in [(-2,0),(0,-2),(2,0),(0,2)]:
            e(23,u+dx-1,8+dy,u+dx+1,10+dy)
        r(18,u,9,u,9)


def small(d,face):
    b=Brush(d,24,24)
    e,p,l=b.oval,b.p,b.line
    e(0,1,7,22,22)
    e(5,2,8,21,21)
    e(6,2,8,21,20)
    e(7,2,8,21,19)
    e(8,3,8,20,18)
    e(4,5,8,18,14)
    p(9,4,13,7,9,14,9,8,11)
    l(19,6,11,8,10,12,10)
    l(23,7,11,10,10)
    l(13,4,17,8,19,15,19,19,17)
    l(12,6,19,9,20,16,20)
    l(10,9,21,14,21)
    for x in [[7,15],[4,10],[],[12,18]][face]:
        l(0,x,15,x+2,15)
    if face == 3:
        b.box(23,16,12,17,12)
    return b.img


def wolf(d,face):
    b=Brush(d,64,64)
    p,e,l=b.p,b.oval,b.line
    side=face%2
    back=face==2
    if side:
        p(5,41,35,50,32,53,23,60,16,57,25,62,24,61,36,55,42,43,41,edge=0)
        p(8,49,37,56,31,59,21,58,29,62,26,59,34,53,39)
    for i,x in enumerate([18,24,40,47] if side else [18,24,39,45]):
        u=x+(3 if i>1 else -3) if side else x
        p(5,x-5,37,x+5,37,x+3,49,u+2,58,u+1,62,u-5,62,u-5,59,u-2,57,x-3,49,edge=0)
        l(7,x,44,u,58,w=2)
        l(15,u-4,60,u,60)
    e(5,12,26,52,48,edge=0)
    p(7,16,35,23,27,46,28,50,33,38,31,42,36,31,33,34,39)
    x=16 if side else 32
    p(6,x-11,24,x+10,18,x+17,26,x+14,26,x+18,36,x+12,33,x+11,44,x+3,52,
      x+3,48,x-7,55,x-7,48,x-12,49,x-10,38,x-15,44,edge=0)
    p(16,x-10,28,x+10,26,x+8,35,x+12,35,x+5,44,x+4,40,x-5,51,x-4,45,x-10,46)
    p(15,x-7,34,x+9,33,x+2,43,x,40,x-6,46)
    for a in [-1,1]:
        p(6,x+a*4,20,x+a*12,7,x+a*13,21,x+a*9,29,edge=0)
        p(15,x+a*6,19,x+a*11,11,x+a*10,21)
    e(6,x-11,16,x+11,35,edge=0)
    p(7,x-11,24,x-4,17,x+10,20,x+2,21,x+7,24,x,29)
    if back:
        p(7,26,41,34,38,44,42,43,50,48,54,37,60,31,57,35,54,29,50,edge=0)
        l(16,36,58,44,54,39,53)
    else:
        u=x-6*side
        p(14,u-8,30,u+6,29,u+7,35,u,39,u-7,36,edge=0)
        p(16,u-7,31,u,30,u+5,34,u,37,u-7,35)
        p(0,u-3,33,u+2,33,u,36)
        for a in ([1] if side else [-1,1]):
            l(0,u+a,28,u+8*a,25,w=3)
            l(22,u+3*a,28,u+6*a,27)
        p(0,u-2,21,u-4*side,6,u+2,17,u+2,22,edge=14)
        l(23,u,21,u,26)
        l(23,u-2,23,u+2,23)
    return b.img.transpose(0) if face==3 else b.img


def dragon(d,face):
    b=Brush(d,160,160)
    p,e,l=b.p,b.oval,b.line
    side=face%2
    back=face==2
    x=42 if side else 80
    for a in ([-1,1] if not side else [1]):
        def pts(seq):
            return [80+a*i if j%2==0 else i for j,i in enumerate(seq)]
        p(5,*pts([9,88,19,46,37,21,62,6,55,20,73,38,78,67,74,101,64,88,57,91,50,103,43,96,26,107]),edge=0)
        p(6,*pts([17,80,29,47,52,25,69,41,73,81,62,73,57,83,44,72,34,89]))
        p(11,*pts([19,80,37,48,49,39,38,69,35,81,31,76]))
        p(12,*pts([56,33,65,42,70,66,63,60]))
        for dx,dy in [(32,95),(54,91),(75,90)]:
            l(8,*pts([51,26,dx,dy]),w=2)
        l(7,*pts([5,84,25,45,48,23,58,12,54,24,70,40,76,70]),w=5)
        l(9,*pts([6,82,25,44,51,22,56,14]),w=2)
        p(18,*pts([42,29,46,13,62,5,56,22]),edge=17)
        p(19,*pts([46,23,48,14,60,7]))
    # Coiled tail and ribbed chest.
    for i in range(32,-1,-1):
        u=89+i*2 if side else 81+i*2
        v=109+int(28*(1-(i-17)**2/289))
        r=18-i//2
        e(5,u-r-1,v-r-1,u+r+1,v+r+1,edge=0)
        e(7,u-r+2,v-r,u+r,v+4)
        p(8,u-2,v-r,u+2,v-r-6,u+5,v-r+2)
    e(6,42,75,119,137,edge=0)
    p(7,55,85,x-18,57,x+11,52,91,84,110,107,79,129,55,119,edge=0)
    for i in range(10):
        u=x+int((81-x)*i/10)
        v=64+i*7
        r=11+i
        p(7 if back else 14,u-r,v,u,v+5,u+r,v,u+r-4,v+7,u,v+12,u-r+4,v+6,edge=5)
        l(8 if back else 15,u-r+2,v+2,u,v+7,u+r-3,v+2,w=2)
    for a in [-1,1]:
        u=80+a*32
        e(6,u-15,97,u+15,128,edge=0)
        p(7,u-9,104,u+12,103,u+16,129,u+9,134,u+14,151,u-19,151,u-9,121,edge=0)
        p(8,u-9,112,u+7,106,u+10,116,u,113,u+4,120,u-6,125)
        for dx in (-10,0,10):
            p(15,u+dx-4,145,u+dx+3,143,u+dx+4,151,u+dx-6,158,edge=0)
            l(23,u+dx,146,u+dx-4,155)
        for i in range(3):
            k=66+i*9
            p(7,u-a*12,k,u+a*6,k-3,u+a*15,k-12,u+a*9,k+8,u,k+13,u-a*14,k+9,edge=0)
            l(9,u-a*9,k+1,u+a*8,k-3)
    for a in [-1,1]:
        p(17,x+a*8,42,x+a*19,19,x+a*35,10,x+a*24,34,x+a*19,49,edge=0)
        p(19,x+a*11,41,x+a*21,20,x+a*32,13,x+a*19,38)
        for dy in [0,12]:
            p(6,x+a*12,42+dy,x+a*35,26+dy,x+a*26,48+dy,x+a*15,58+dy,edge=0)
            l(8,x+a*18,41+dy,x+a*30,33+dy,w=2)
    e(6,x-23,30,x+22,69,edge=0)
    p(8,x-19,41,x,18,x+16,37,x+4,32,x+1,48,edge=5)
    if not back:
        u=x-12*side
        p(7,u-20,56,u,47,u+15,54,u+12,67,u,75,u-16,70,edge=0)
        p(8,u-16,56,u+6,53,u+10,60,u-16,63)
        l(0,u-15,65,u,67,u+10,64,w=2)
        for i in [-10,-5,6]:p(23,u+i,65,u+i+3,65,u+i,70)
        for a in ([1] if side else [-1,1]):
            p(0,u+a*3,46,u+a*18,41,u+a*12,51,u+a*5,50)
            l(22,u+a*6,47,u+a*14,44,w=2)
            l(5,u+a*6,58,u+a*10,56,w=2)
    return b.img.transpose(0) if face==3 else b.img


def frame(d,face,gear=False):
    if d.cut in ('slime','dragon','wolf'):
        if gear:
            return Brush(d,d.width,d.height).img
        return {'slime':small,'wolf':wolf,'dragon':dragon}[d.cut](d,face)
    return figure(d,face,gear)
