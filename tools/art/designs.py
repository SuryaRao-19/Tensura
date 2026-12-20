"""Original M05 pixel studies. Colour ramps run from shadow to light."""
from dataclasses import dataclass

SKIN = {
    'peach':'a3545b e7947e ffc8a0 ffe2be', 'warm':'854654 c87261 f2a279 ffc797',
    'bronze':'5a3746 9e5351 c47856 f2a675', 'green':'244145 49765a 83ae6b bfdc88',
    'sage':'263d40 52765c 8ab17a c5dfa0', 'dark':'252339 47405a 75627b b69aae',
    'teal':'16404f 287977 4dafa0 9dd89f', 'ember':'641e3c bc3436 ee6841 ffab46',
    'orc':'4c3340 855453 b97960 e7a574', 'sky':'295eb7 3387dc 46bbfc 8feaff'}
HAIR = {
    'ice':'324875 5282ab 73bbe0 a2dffe d4f7ff', 'ink':'111323 202337 343852 515579 777aa1',
    'snow':'454660 797c99 a6b4c8 d9e4ee fffffb', 'coal':'161527 2c283a 454154 67637a 938899',
    'ruby':'501935 8e2037 cf3038 f55142 ff9170', 'pink':'8e3959 c86885 ed93a9 ffbfcc ffe4e4',
    'lilac':'402352 663a87 9059b5 b885de e6b8ff', 'blue':'111732 182959 294486 466cb0 86ade5',
    'oak':'381e2a 633236 894939 b86741 ed9b55', 'leaf':'155050 268564 50b679 85df8f c4fcad',
    'fire':'911536 d72b2b ff6123 ffb425 ffec7e', 'storm':'121529 232c46 3d4c6f 677da6 a9d0ea',
    'aqua':'133b9e 1960c8 248be8 3ac8ff 90f5ff', 'fin':'183451 235865 268782 47c8ab a0efe0'}
CLOTH = {
    'night':'11142a 1c243f 343f62 506589','snow':'4c526f 929fc2 c8d8ec f4f4ff',
    'scarlet':'451c36 882335 c5343a f76147','violet':'251b46 44316f 67439f 9769c9',
    'indigo':'182040 233970 3f62a2 729cd1','hide':'3c2430 653835 9b5438 c87c46',
    'leaf':'112f3e 1b6558 33a25d 8ede72','fire':'481a32 852335 c9392d f9732e',
    'armor':'121526 28273c 434562 777990','slime':'124697 397dda 5ad9ff c0faff'}
TRIM = {'gold':'965136 f1ad4a ffe392','fur':'855449 c38c5d f1ce94','red':'812141 da3549 ff8173',
        'blue':'20387c 468ee5 93e5ff','mint':'167471 38d5b4 b7ffcd','lilac':'563b7b 9867d0 e4bcff',
        'foam':'156ec8 7eeaff dbffff'}
IRIS = {'amber':'853826 e78e1c ffe164','blue':'21549c 389ce8 8aeeff','red':'842941 e74558 ff9882',
        'jade':'0d6068 36c596 b4ff9f','pink':'9f3973 ec72a3 ffc2df','lilac':'493783 895cda e5b9ff'}

@dataclass(frozen=True)
class Look:
    actor: str
    stage: str
    hair: str
    coat: str
    trim: str
    eye: str
    cut: str
    skin: str = 'peach'
    horns: str = ''
    gear: str = ''
    width: int = 32
    height: int = 48

    @property
    def key(self):
        return self.actor+'_'+self.stage

    @property
    def palette(self):
        return ('0d1022 '+SKIN[self.skin]+' '+HAIR[self.hair]+' '+CLOTH[self.coat]+
                ' 4c5169 99a4c4 d6dfec '+TRIM[self.trim]+' '+IRIS[self.eye]+' fffdf4').split()

    @property
    def broad(self):
        return self.cut in ('beard','king','smith','chief','boar','flame') or self.stage == 'ogre'

    @property
    def long(self):
        return self.cut in ('bob','princess','fall','ponytail','leaf','veil')

OGRES = (
    ('benimaru','ruby','scarlet','gold','red','spike','pair','katana'),
    ('shuna','pink','snow','red','pink','princess','pale','sash'),
    ('shion','lilac','violet','gold','lilac','ponytail','single','greatsword'),
    ('souei','blue','night','blue','blue','sweep','single','blade'),
    ('hakurou','snow','snow','gold','red','sage','pale','katana'),
    ('kurobe','coal','hide','red','amber','smith','pair','hammer'))
LOOKS = [
    Look('rimuru_slime','cave','aqua','slime','foam','blue','slime','sky',width=24,height=24),
    Look('rimuru_human','after_shizu','ice','night','fur','amber','bob',gear='mask'),
    Look('veldora','sealed','storm','armor','gold','amber','dragon','dark',width=160,height=160),
    Look('shizu','traveler','ink','snow','red','red','fall',gear='mask'),
    Look('ranga','named','storm','night','blue','amber','wolf','dark',width=64,height=64),
    Look('gobta','scout','coal','hide','blue','amber','tuft','green',gear='blade'),
    Look('rigurd','elder','snow','hide','gold','amber','elder','sage',gear='staff'),
    Look('rigurd','named','snow','night','gold','amber','chief','sage',gear='sash')]
for actor, hair, coat, trim, eye, cut, horns, gear in OGRES:
    for stage in ('ogre','named'):
        LOOKS.append(Look(actor,stage,hair,coat if stage=='named' else 'hide',trim,eye,cut,
                          'bronze' if stage=='ogre' and cut in ('spike','smith') else
                          'warm' if stage=='ogre' or cut in ('smith','sage') else 'peach',horns,gear))
LOOKS += [
    Look('kaijin','smith','oak','hide','gold','blue','beard','warm',gear='hammer'),
    Look('gazel','king','ink','armor','gold','amber','king','bronze',gear='cloak'),
    Look('gabiru','warrior','fin','indigo','gold','amber','lizard','teal',gear='spear'),
    Look('treyni','dryad','leaf','leaf','mint','jade','leaf',gear='bloom'),
    Look('gelmud','majin','coal','violet','gold','red','veil','dark',gear='visor'),
    Look('geld_orc','lord','coal','armor','fur','red','boar','orc',gear='cleaver',width=96,height=96),
    Look('geld_orc','disaster','ruby','night','red','amber','boar','dark',gear='cleaver',width=112,height=112),
    Look('geld_successor','warrior','oak','hide','gold','amber','boar','orc',gear='shield',width=64,height=64),
    Look('ifrit','spirit','fire','fire','gold','amber','flame','ember','pair',width=96,height=96)]
