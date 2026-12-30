import math,copy
from PIL import ImageDraw
lang=json.loads((root/'lang/en.json').read_text())
palette=dict(pine='b67b49',cedar='99533b',oak='764528',dark='3d291d',black='171318',iron='645e55',straw='e5ba68',teal='158779',glass='afdede',white='faf4dd',purple='8d57ab',orange='df7729',green='688934',blue='377bc4',red='bd3930',yellow='efbe30',seed='97602e',grey='9d968b',cream='ebcd99',brown='665142',navy='283449',gold='e69d39',forest='175542')
def rgb(c):return tuple(bytes.fromhex(palette[c]))
atlas=Image.new('RGBA',(128,64))
for i,c in enumerate(palette):
    for x in range(16):
        for y in range(16):
            v=random.randint(-10,10)
            if c in ['pine','cedar','oak','dark','brown','cream']:v+=int(math.sin(x*4+y*.25)*9)
            base=rgb(c if c!='seed' else random.choice(['dark','straw','cream','oak','gold']))
            atlas.putpixel((16*(i%8)+x,16*(i//8)+y),tuple(max(0,min(255,b+v)) for b in base)+(255,))
atlas.save(root/'textures/entity/haven.png')
def B(x,y,z,w,h,d,c,rz=0,rx=0,ry=0,pivot=None,name=None):
    box(name or 'p'+str(len(parts)),x,y,z,w,h,d,0,pivot or [x+w/2,y+h/2,z+d/2])
    e=parts[-1]
    i=list(palette).index(c)
    for f in e['faces'].values():
        f['texture']='#haven'
        f['uv']=[v+16*(i%8 if k%2==0 else i//8) for k,v in enumerate(f['uv'])]
    e.update(rotationZ=rz,rotationX=rx,rotationY=ry)
def shape(path,an=[]):
    save('shapes/'+path,dict(textureWidth=128,textureHeight=64,textures=dict(haven='owlwood:entity/haven'),elements=parts,animations=an))
def block(code,title,cls='Block',be=None,width=14,height=15,angle=0,base=None,drop=None,light=False,extra={}):
    path='block/'+(base or code)
    if not base:shape(path)
    bounds=dict(x1=(16-width)/32,y1=0,z1=(16-width)/32,x2=(16+width)/32,y2=height/16,z2=(16+width)/32)
    data={'code':code,'class':cls,'shape':dict(base='owlwood:'+path,rotateY=angle),'textures':dict(haven=dict(base='owlwood:entity/haven')),'drawtype':'json','blockMaterial':'Wood','sideopaque':{'all':False},'sidesolid':{'all':False},'lightabsorption':0,'resistance':.6,'collisionbox':bounds,'selectionbox':bounds}
    if be:data['entityClass']=be
    if light:data['lightHsv']=[7,1,10]
    if not drop:data['creativeinventory']={'general':['*']}
    else:data['drops']=[dict(type='block',code='owlwood:'+drop,quantity=dict(avg=1,var=0))]
    save('blocktypes/'+code,data|extra)
    lang['block-'+code]=title
def icon(code,title,c,kind='bag',cls='Item'):
    pic=Image.new('RGBA',(16,16)); pen=ImageDraw.Draw(pic)
    def poly(points,color):pen.polygon(points,rgb(color))
    if kind=='feather':
        poly([(1,14),(5,6),(11,2),(14,1),(13,7),(8,11),(6,11)],c)
        pen.line((1,15,12,4),rgb('cream'))
    elif kind=='petal':
        for x,y in [(7,4),(4,9),(10,10)]:pen.ellipse((x-3,y-3,x+2,y+3),rgb(c),rgb('dark'))
    elif kind=='book':
        pen.rectangle((2,1,13,14),rgb('oak'));pen.rectangle((3,11,13,13),rgb('cream'));pen.rectangle((3,1,14,10),rgb(c))
        poly([(6,8),(8,4),(12,3),(10,7)],'straw')
    elif kind=='bug':
        pen.ellipse((2,6,13,10),rgb(c));pen.line([(3,13),(6,5),(10,12)],rgb('green'),2);pen.line((11,7,15,2),rgb('dark'));pen.point((12,7),rgb('yellow'))
    elif kind=='rug':
        for i in range(2,15,2):pen.line((i,2,i,14),rgb(c));pen.line((2,i,14,i),rgb('forest'))
    elif kind=='shard':poly([(2,13),(6,4),(13,1),(11,10)],c);pen.line((3,13,11,4),rgb('glass'))
    else:
        poly([(3,3),(12,3),(11,6),(14,12),(12,15),(3,15),(1,12),(4,6)],c)
        pen.line((4,6,11,6),rgb('dark'),2)
        for x in range(4,12):pen.point((x,random.randrange(9,14)),rgb('straw'))
    pic.save(root/('textures/item/'+code+'.png'))
    save('itemtypes/'+code,{'code':code,'class':cls,'texture':dict(base='owlwood:item/'+code),'creativeinventory':{'general':['*']},'maxstacksize':1 if kind=='book' else 64})
    lang['item-'+code]=title
icon('chickenfeed','Chicken feed','oak')
icon('cricket','Giant cricket','forest','bug')
icon('vinerug','Vine rug','green','rug')
icon('shard','White crystal shard','white','shard')
icon('birdbook','Birdwatcher Book','forest','book','AvianBook')
parts=[]
B(4,1,7,7,2,2,'forest',-8);B(10,1,6.5,2,2,3,'green')
for z in [6,9]:
    B(5,1,z,4,.65,.65,'green',-40);B(3,1,z,3.5,.45,.5,'brown',45)
    B(10,3,z,4,.23,.23,'dark',25);B(11,2,z,.5,.55,.55,'black')
block('giantcricket','Giant cricket',width=11,height=5,extra=dict(behaviors=[dict(name='RightClickPickup',properties=dict(dropsPickupMode=True))],drops=[dict(type='item',code='owlwood:cricket',quantity=dict(avg=1,var=0))],collisionbox=None))
save('patches/cricket',[dict(op='add',path='/behaviors/0',value=dict(name='AvianUnderStone'),file='game:blocktypes/stone/loosestones.json')])
parts=[]
B(0,10,0,16,2,16,'pine')
for x in [1,12]:
    for z in [1,12]:B(x,0,z,3,10,3,'oak')
    B(x+.5,2,4,2,2,8,'cedar')
B(4,6,12,8,2,2,'oak')
B(5,12,9,5,3,.6,'cream')
for x in [5,9.4]:B(x,12,6,.6,3,3,'pine')
B(1,12,4,1,.6,6,'dark',ry=-20);B(.5,12,9,3.6,1.3,1.3,'iron',ry=-20)
B(11,12,3,4,.5,4,'pine');B(12.5,12.5,4.5,1,.08,1,'dark')
for x,a in [(10,40),(12.5,-40)]:B(x,13,10,3.5,.6,4,'dark',a)
block('carpenterssmallworkspace',"Carpenter’s Small Workspace",'AvianBench','AvianPlans',16,12)
def disk(y,r,h,c):
    for i in range(3):B(8-r,y,8-r*.57,2*r,h,1.14*r,c,ry=60*i)
def roof(x,y,z,w,d,c,angle=35):
    for side in [-1,1]:
        length=w/2/math.cos(math.radians(angle))
        B(x-length/2+side*w/4,y-w/4*math.tan(math.radians(angle)),z,length,.8,d,c,-side*angle)
for style in ['cabin','tall','gazebo']:
    for fill in ['empty','full']:
        parts=[]
        if style=='cabin':
            B(.5,0,2,15,1,12,'cedar')
            for z in [2,13]:B(.5,1,z,15,1,1,'pine')
            for x in [3,12]:
                B(x,1,5,1,9,6,'pine')
                u=1 if x==3 else 13
                if fill=='full':B(u,1,5,2,5,6,'cream')
                for y in [1,3.5,6]:B(u-.1,y,4.8,2.2,.23,6.4,'iron')
                for zz in [4.8,8,11]:B(u if x==3 else u+1.8,1,zz,.23,5,.23,'iron')
            for k in range(2):
                for j in range(4):B(0,8+j*.95,1+j*1.75 if k==0 else 13-j*1.75,16,.8,2.3,'cedar' if j%2 else 'pine',rx=-28 if k==0 else 28)
            if fill=='full':B(4,1,5,8,5,6,'seed')
        else:
            tall=style=='tall';r=2.5 if tall else 5
            disk(0,r+2,.65,'teal');disk(.65,r+.4,2,'teal')
            for j in range(6):
                B(7.4,1,7.4-r,1.2,1.2,.32,'black',ry=j*60,pivot=[8,1,8])
                B(7.85,2.5,8-r,.3,9 if tall else 6,.25,'glass',ry=j*60,pivot=[8,2,8])
            if fill=='full':disk(2.5,r-.1,8 if tall else 5,'seed')
            for j in range(5 if tall else 7):disk((11.4 if tall else 8.5)+j*.85,(4.1-j*.78 if tall else 6.8-j*.95),.88,'teal')
            B(7.8,14,7.8,.4,2,.4,'iron')
        code='birdfeeder-'+style+'-'+fill
        block(code,'Birdfeeder '+style.title()+(' (filled)' if fill=='full' else ''),'AvianFeeder','AvianFood',9 if style=='tall' else 15,13 if style=='cabin' else 16,drop=code.replace('full','empty') if fill=='full' else None)
def hole(x,y,z,r):
    B(x-r,y-r*.6,z,2*r,1.2*r,.16,'black')
    B(x-r*.6,y-r,z-.02,1.2*r,2*r,.16,'black')
for style,colors in dict(leanto=['purple','orange','green'],aframe=['blue','red','yellow'],inn=['wood','white'],crude=['wood'],nest=['wood']).items():
    for color in colors:
        parts=[]
        c=color if color!='wood' else 'oak'
        wall=style in ['leanto','inn','crude']
        if style=='nest':
            disk(0,4,1,'straw')
            for i in range(24):B(5.8,.5+i//8,3-i//8*.5,4.4,1,1.3,['oak','straw','pine'][i%3],ry=i*45+i//8*22,pivot=[8,0,8])
        elif style=='inn':
            B(.5,0,5,15,1,11,'pine')
            for x,h,z in [(3,5,6),(13,5,6),(8,12,7)]:
                B(x-2.45,1,z,4.9,h,16-z,c)
                for j in range(3):B(x-2+j*.6,h+1+j*.55,z,4-j*1.2,.55,16-z,c)
                roof(x,h+2.6,z-.7,5.9,16.7-z,'cream' if color=='white' else 'pine')
                hole(x,h-1,z-.14,.96)
            B(6,1,5,4,4,2,c);B(7,1,4.8,2,3,.3,'black');roof(8,6,4,5,3,'pine')
        elif style=='leanto':
            B(3,0,5,10,1,11,'forest');B(4,1,7,8,10,9,c)
            for i in range(4):B(4,11+i*.8,8+i*2,8,.8,8-i*2,c)
            B(3,12,4.3,10,1,12,c,rx=-21)
            hole(8,6.8,6.85,1.25);B(6.5,4.8,6,3,.6,1,'iron');B(11,9,6.7,1.2,1,.4,'iron')
        else:
            crude=style=='crude';z=6 if crude else 3
            B(2,0,z-2,12,1,12,c);B(3,1,z,10,8,10,'pine' if crude else c)
            for j in range(5):B(3+j,9+j, z,10-2*j,1,10,'pine' if crude else c)
            roof(8,14,z-1,13,11,'brown' if crude else c,45)
            hole(8,7.2,z-.15,1.45)
            if crude:B(7.7,4,2,.6,.6,4,'iron')
        base='birdhouse-'+style+('-'+color if style not in ['nest','crude'] else '')+('-north' if wall else '')
        for i,face in enumerate(['north','east','south','west'] if wall else ['north']):
            block(base.replace('north',face),'Birdhouse '+dict(leanto='Lean-to',aframe='A-frame').get(style,style.title())+(' ('+color.title()+')' if len(colors)>1 else ''),'AvianMount',None if style=='nest' else 'AvianHouse',15 if style=='inn' else 12,4 if style=='nest' else 16,-90*i,base if i else None,base if i else None,color=='white')
ingredients=dict(W='game:plank-*',S='game:stick',F='game:flaxfibers',B='game:bowl-*-fired',G='owlwood:chickenfeed',V='owlwood:vinerug',H='game:hay-normal-ud',P='game:paper-parchment',Q='game:clearquartz',R='game:wildvine-section-north')
def recipe(key,out,pattern,nums={},item=False,qty=1,custom={}):
    ing={}
    for k in set(pattern)-set(',_'):
        ing[k]=dict(type='block' if k in 'BHRDX' else 'item',code=(ingredients|custom)[k],quantity=nums.get(k,1))
    rows=pattern.split(',')
    save('recipes/grid/'+key,dict(ingredientPattern=pattern,width=len(rows[0]),height=len(rows),ingredients=ing,output=dict(type='item' if item else 'block',code='owlwood:'+out,quantity=qty)))
recipe('bench','carpenterssmallworkspace','WWW,SFS,S_S')
recipe('cabin','birdfeeder-cabin-empty','WSB,FG_',dict(G=2,S=6,F=8,W=8))
recipe('tall','birdfeeder-tall-empty','G,B,F',dict(G=4,B=4,F=4))
recipe('gazebo','birdfeeder-gazebo-empty','GB,SF',dict(G=6,S=6,B=6,F=12))
recipe('rug','vinerug','RR,RR',item=True)
recipe('book','birdbook','FP,SP',item=True)
recipe('nest','birdhouse-nest','S_S,FSF')
recipe('crude','birdhouse-crude-north','SW',dict(S=2,W=2))
recipe('inn','birdhouse-inn-wood-north','GSF,HW_',dict(S=4,F=12,W=12))
recipe('shard','shard','Q',item=True,qty=2)
recipe('glow','birdhouse-inn-white-north','XI',custom=dict(X='owlwood:birdhouse-inn-wood-north',I='owlwood:shard'))
for i,bug in enumerate(['game:creature-earthworm','game:creature-earthworm-dead','game:insect-grub','game:insect-termite','owlwood:cricket']):
    recipe('feed'+str(i),'chickenfeed','AT',item=True,custom=dict(A='game:grain-*',T=bug))
for i,(c,flower) in enumerate(zip('purple orange green blue red yellow'.split(),'heather orangemallow mugwort cornflower ghostpipered daffodil'.split())):
    icon('petals-'+c,c.title()+' petals',c,'petal')
    icon('feather-'+c,c.title()+' feather',c,'feather')
    recipe('petals'+c,'petals-'+c,'D',item=True,qty=2,custom=dict(D='game:flower-'+flower+'-free'))
    if i<3:recipe(c,'birdhouse-leanto-'+c+'-north','GS,WI',dict(S=12,W=5),custom=dict(I='owlwood:petals-'+c))
    else:recipe(c,'birdhouse-aframe-'+c,'GSF,VWI',dict(S=6,F=8,W=8),custom=dict(I='owlwood:petals-'+c))
def loadjson(path):return json.loads((root/(path+'.json')).read_text())
owl=loadjson('entities/owl')
owl['server'].pop('spawnconditions',None)
save('entities/owl',owl)
snow=copy.deepcopy(owl);snow['code']='snowyowl'
snow['client']['textures']['pelt']['base']='owlwood:entity/snow'
snow['client']['shape']['base']='owlwood:entity/snowyowl'
snowshape=loadjson('shapes/entity/owl');snowshape['textures']['pelt']='owlwood:entity/snow'
save('shapes/entity/snowyowl',snowshape)
snowtex=im.copy()
for x in range(48):
    for y in range(16):
        n=random.randint(204,247) if random.random()>.12 else 130
        snowtex.putpixel((x,y),(n,n,min(255,n+7),255))
snowtex.save(root/'textures/entity/snow.png')
save('entities/snowyowl',snow)
lang.update({'entity-snowyowl':'Snowy owl','item-creature-snowyowl':'Snowy owl'})
for name,colors in dict(bluebird='blue orange navy',crow='black navy black',redbird='red red dark',finch='yellow cream black',parrot='red yellow blue',dove='white cream grey',sparrow='brown cream oak',chickadee='black white grey',hawk='oak cream dark',duck='forest brown grey').items():
    head,chest,wing=colors.split()
    parts=[]
    B(4,2,5.5,8,4,5,chest,name='body')
    B(2,4,5.6,4,4,4.8,head,name='head')
    B(.3,4.7,7,2,1,2,'black' if name in ['crow','sparrow','chickadee'] else 'gold')
    B(11,4,6,5 if name=='parrot' else 3,1,4,wing,-12)
    if name=='redbird':B(4,7,7,2,2,2,'red',-25)
    if name=='duck':B(1,4.6,6.6,2,1,2.8,'orange')
    for i in [0,1]:
        B(2.6,6,5.4+4.8*i,1,1,.42,'white')
        B(2.65,6.1,5.3+5*i,.75,.75,.4,'black')
        B(5,0,6+i*3,2,2,1,'gold')
        span=2 if name=='duck' else 7
        B(5,5,10 if i else 6-span,6,1,span,wing,pivot=[6,5,10 if i else 6],name='wing'+str(i))
    parts[0]['attachmentpoints']=[dict(code='Center',posX=4,posY=2,posZ=2.5)]
    shape('entity/'+name,[anim] if 'wing0' in anim['keyframes'][0]['elements'] else loadjson('shapes/entity/owl')['animations'])
    bird=copy.deepcopy(owl);bird['code']=name;bird['drops']=[]
    scale=1.2 if name in ['duck','hawk','crow','parrot'] else .68
    bird['hitboxSize']=dict(x=.46*scale,y=.52*scale);bird['eyeHeight']=.38*scale
    bird['client'].update(size=scale,textures=dict(haven=dict(base='owlwood:entity/haven')),shape=dict(base='owlwood:entity/'+name))
    save('entities/'+name,bird)
    lang['entity-'+name]=lang['item-creature-'+name]=name.title()
for style in ['tall','gazebo','cabin']:
    lang['blockdesc-birdfeeder-'+style+'-empty']='Right-click with chicken feed, grain, seeds, worms, grubs, termites or a giant cricket.'
save('lang/en',lang)
