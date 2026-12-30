import math,copy
from PIL import ImageDraw
lang=json.loads((root/'lang/en.json').read_text())
palette=dict(pine='b67b49',cedar='99533b',oak='764528',dark='3d291d',black='171318',iron='645e55',straw='e5ba68',teal='158779',glass='afdede',white='faf4dd',purple='8d57ab',orange='df7729',green='688934',blue='377bc4',red='bd3930',yellow='efbe30',seed='97602e',grey='9d968b',cream='ebcd99',brown='665142',navy='283449',gold='e69d39',forest='175542',sky='5b9fe0',rust='b35a2c',slate='4a5058',tan='d3a873',lime='7cc043',mask='26141a')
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
    if not drop:data['creativeinventory']=tabs()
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
    save('itemtypes/'+code,{'code':code,'class':cls,'texture':dict(base='owlwood:item/'+code),'creativeinventory':tabs(),'maxstacksize':1 if kind=='book' else 64})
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
    for i in range(3):B(8-r,y-.015*i,8-r*.57,2*r,h+.03*i,1.14*r,c,ry=60*i)
def gable(x,y0,y,z,w,d,c,angle,roofy,steps=6):
    """Stacked boxes that fill the triangle under a roof without poking through it."""
    t=math.tan(math.radians(angle));under_=roofy+.4-.4/math.cos(math.radians(angle))-.08
    h=(under_-y0)/steps
    for j in range(steps):
        half=min(w/2,(under_-(y0+(j+1)*h))/t)
        if half>.15:B(x-half,y0+j*h,z+.02*(j+1),2*half,h+.01,d-.04*(j+1),c)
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
        block(code,'Birdfeeder '+style.title()+(' (filled)' if fill=='full' else ''),'AvianFeeder','AvianFood',9 if style=='tall' else 15,13 if style=='cabin' else 16,drop=code.replace('full','empty') if fill=='full' else None,
            # Slimmer than the model: a chicken must get within .6 blocks of the center to eat, corners included.
            extra={} if style=='tall' else dict(collisionbox=dict(x1=.14,y1=0,z1=.14,x2=.86,y2=13/16 if style=='cabin' else 1,z2=.86)))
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
                gable(x,h+1,0,z,4.9,16-z,c,35,h+2.6)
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
            gable(8,9,0,z,10,10,'pine' if crude else c,45,14,8)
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
# Each species: main, breast, wing, wing tip, tail and beak color, then its own shape.
# body (length, height, width), head size, beak (length, height), tail (length, width, tilt)
species=dict(
 bluebird=dict(c='blue rust sky navy navy black',body=(7,4,4.6),head=3.9,beak=(1.3,.8),tail=(3.5,3,-10),belly='white'),
 redbird=dict(c='red red red dark red orange',body=(7,4.2,4.6),head=3.9,beak=(1.5,1.5),tail=(4.5,2.6,-14),crest='red',mask='mask'),
 finch=dict(c='yellow yellow black white black orange',body=(6.4,3.8,4.4),head=3.7,beak=(1.2,1.2),tail=(3,2.6,-10),cap='black'),
 sparrow=dict(c='brown cream oak dark oak slate',body=(6.6,4,4.6),head=3.8,beak=(1.1,1.1),tail=(3.2,2.4,-6),cap='cedar',mask='black'),
 chickadee=dict(c='grey cream slate white slate black',body=(6,4.4,5),head=4.3,beak=(.9,.7),tail=(3.6,2,-8),cap='black',mask='black',cheek='white'),
 dove=dict(c='grey tan grey slate white slate',body=(8,4.4,4.8),head=3.3,beak=(1.4,.6),tail=(5.5,3.2,-6)),
 crow=dict(c='black black black mask black slate',body=(8,4.2,4.6),head=3.9,beak=(2.7,1.3),tail=(4.5,3.4,-10)),
 hawk=dict(c='oak cream oak dark rust gold',body=(8,4.8,5),head=3.9,beak=(1.3,1.2),tail=(4.6,4.4,-8),hook='dark',span=1.25,bars='oak',brow='dark'),
 parrot=dict(c='red red yellow blue blue cream',body=(7,4.6,4.6),head=4.2,beak=(1.6,2),tail=(8,2,-24),hook='black',cheek='white'),
 duck=dict(c='grey brown brown slate white orange',body=(9,4.2,6),head=3.7,beak=(2.4,.7),tail=(2,3,22),neck='forest',collar='white',span=.8))
for name,d in species.items():
    main,chest,wing,tip,tail,bill=d['c'].split()
    L,H,W=d['body'];h=d['head'];legs=.9 if name=='duck' else 1.8
    x0=4;y0=legs;z0=8-W/2;duck=name=='duck'
    parts=[]
    B(x0,y0,z0,L,H,W,main,name='body')
    B(x0-.45,y0-.3,z0+.35,L*.55,H*.72,W-.7,chest,name='breast')
    B(x0+L*.45,y0-.25,z0+.6,L*.45,1.2,W-1.2,d.get('belly',chest),name='belly')
    for j in range(3 if 'bars' in d else 0):B(x0-.52,y0+.5+j*.9,z0+.9+j%2*.5,.2,.35,W-2.6,d['bars'],name='bar'+str(j))
    hx=x0-h*.55;hy=y0+H-h*.3+(2.2 if duck else 0);hz=8-h/2
    if duck:
        B(x0-.7,y0+H-1.6,8-1.3,2.6,3.6,2.6,d['neck'],name='neck')
        B(x0-.85,y0+H-.5,8-1.45,2.9,.6,2.9,d['collar'],name='collar')
    B(hx,hy,hz,h,h*.92,h,d.get('neck',main),name='head',pivot=[hx+h*.6,hy,8])
    at=len(parts)
    bl,bh=d['beak'];by=hy+h*.3
    if duck:
        B(hx-bl+.2,by-.1,8-1.2,bl,bh,2.4,bill,name='beak')
    else:
        B(hx-bl+.1,by+(.5 if 'hook' in d else 0),8-.75,bl,bh-(.5 if 'hook' in d else 0),1.5,bill,name='beak')
        if 'hook' in d:B(hx-bl+.05,by-.25,8-.6,.7,1.1,1.2,d['hook'],name='hook')
    if 'mask' in d:B(hx-.12,hy-.05,8-h*.36,h*.4,h*.32,h*.72,d['mask'],name='mask')
    if 'cap' in d:B(hx-.1,hy+h*.72,hz-.1,h+.25,h*.28,h+.2,d['cap'],name='cap')
    if 'crest' in d:
        B(hx+h*.2,hy+h*.8,8-.8,h*.7,1.3,1.6,d['crest'],18,name='crest')
        B(hx+h*.65,hy+h*1.1,8-.55,h*.5,1.1,1.1,d['crest'],34,name='crest2')
    for i in [0,1]:
        side=hz+h if i else hz
        if 'cheek' in d:B(hx+h*.25,hy+h*.12,side-.12,h*.6,h*.42,.24,d['cheek'],name='cheek'+str(i))
        B(hx+h*.2,hy+h*.46,side-.2,1,1,.4,'white' if name in ['crow','redbird','hawk','duck'] or main=='black' else 'cream',name='rim'+str(i))
        B(hx+h*.2+.13,hy+h*.46+.13,side-.27,.74,.74,.54,'black',name='pupil'+str(i))
        if 'brow' in d:B(hx+h*.1,hy+h*.46+.95,side-.3,1.6,.3,.6,d['brow'],12,name='brow'+str(i))
        B(5.6,0,8+(-1.6 if i==0 else .6),1,y0+.2,1,bill if duck else 'gold',name='leg'+str(i))
        B(4.4,0,8+(-1.8 if i==0 else .4),2,.35,1.4,bill if duck else 'gold',name='toes'+str(i))
    kids=parts[at:]
    under([p for p in parts if p['name']=='head'][0],[k for k in kids if k['name'][:3] in ('bea','hoo','mas','cap','cre','che','rim','pup','bro')])
    tl,tw,tilt=d['tail']
    B(x0+L-.6,y0+H-1.5,8-tw/2,tl,.8,tw,tail,tilt,pivot=[x0+L-.6,y0+H-1,8],name='tail')
    span=d.get('span',1)
    def feather(n,x,y,z,w,h_,dd,pivot):B(x,y,z,w,h_,dd,tip if n.startswith('hand') else wing,pivot=pivot,name=n)
    wings(x0+.9,y0+H-.9,z0,z0+W,L*.68,H*.86*min(span,1.1),H*.95*span,.85,feather)
    under(parts[0],parts[1:])
    parts[0]['attachmentpoints']=[dict(code='Center',posX=4,posY=2,posZ=2.5)]
    shape('entity/'+name,animations(y0+1))
    bird=copy.deepcopy(owl);bird['code']=name;bird['drops']=[]
    scale=dict(duck=1.05,hawk=1.25,crow=1.1,parrot=1.05,dove=.8).get(name,.66)
    bird['hitboxSize']=dict(x=round(.5*scale,2),y=round(.6*scale,2));bird['eyeHeight']=round(.45*scale,2)
    bird['client'].update(size=scale,textures=dict(haven=dict(base='owlwood:entity/haven')),shape=dict(base='owlwood:entity/'+name),animations=clips(1.3 if scale>1 else 2.4))
    save('entities/'+name,bird)
    lang['entity-'+name]=lang['item-creature-'+name]=name.title()
# Creative items that place the animals
animals=['owl','snowyowl',*species,'squirrel']
def tex(n):return dict(pelt=dict(base='owlwood:entity/'+('snow' if n=='snowyowl' else 'pelt'))) if n in ['owl','snowyowl','squirrel'] else dict(haven=dict(base='owlwood:entity/haven'))
view=dict(rotate=True,translation=dict(x=0,y=3,z=0),rotation=dict(x=-7,y=-37,z=-180),origin=dict(x=.5,y=.32,z=.5))
save('itemtypes/creature',{'code':'creature','class':'ItemCreature','maxstacksize':64,'variantgroups':[dict(code='type',states=animals)],
    'shape':dict(base='owlwood:entity/{type}'),'texturesByType':{'creature-'+n:tex(n) for n in animals},'creativeinventory':tabs('creatures'),
    'guiTransform':view|dict(scale=1.55),'fpHandTransform':dict(translation=dict(x=0,y=0,z=0),scale=1),
    'tpHandTransform':dict(translation=dict(x=-.5,y=-.1,z=-.4),rotation=dict(x=180,y=-16,z=-158),origin=dict(x=.5,y=.1,z=.5),scale=.8),'groundTransform':dict(translation=dict(x=0,y=0,z=0),scale=2.5)})
lang.update({'game:tabname-almostmods':'AlmostMods','book-new':'Spotted: {0} ({1}/12)','book-known':'{0} is already in this book ({1}/12)','book-none':'No bird in clear view within 36 blocks.'})
for style in ['tall','gazebo','cabin']:
    lang['blockdesc-birdfeeder-'+style+'-empty']='Right-click with chicken feed, grain, seeds, worms, grubs, termites or a giant cricket.'
save('lang/en',lang)
