from pathlib import Path
import json,random,zipfile
from PIL import Image
random.seed(37)
root=Path('assets/owlwood')
def tabs(*more):return {t:['*'] for t in ['almostmods','general',*more]}
def save(name,obj):
    path=root/(name+'.json')
    path.parent.mkdir(exist_ok=True,parents=True)
    path.write_text(json.dumps(obj,indent=1))
save('lang/en',{'item-creature-owl':'Barn owl','item-creature-squirrel':'Red squirrel','item-owlskin':'Barn owl skin','block-stuffedowl':'Stuffed barn owl on a post',
    'blockdesc-stuffedowl':'Scares hares and raccoons within 8 blocks.','entity-owl':'Barn owl','entity-squirrel':'Red squirrel'})
im=Image.new('RGB',(64,32))
for i,h in enumerate(['654434','ba8349','fff1ce','221923','eeac34','ac4520','e67a33','773321']):
    for x in range(16):
        for y in range(16):
            shade=random.randint(-13,13)
            if i in (0,1,5,7) and (x+y//4*2)%5==0 and y%4<2:shade-=27
            im.putpixel((16*(i%4)+x,16*(i//4)+y),tuple(int(h[j:j+2],16)+shade for j in [0,2,4]))
(root/'textures/entity').mkdir(exist_ok=True,parents=True)
im.save(root/'textures/entity/pelt.png')
def box(name,x,y,z,w,h,d,c,pivot=None):
    a,b=c%4*16,c//4*16
    faces={}
    for face in 'north south east west up down'.split():
        u,v=(w,d) if face in ['up','down'] else (d if face in ['west','east'] else w,h)
        faces[face]=dict(texture='#pelt',uv=[a,b,a+max(1,u),b+max(1,v)])
    parts.append({'name':name,'from':[x,y,z],'to':[x+w,y+h,z+d],'rotationOrigin':pivot or [x+w/2,y,z+d/2],'faces':faces})
def under(parent,kids):
    """Moves parts into a parent. Child coordinates are relative to the parent's corner."""
    for k in kids:
        parts.remove(k)
        for key in ['from','to','rotationOrigin']:k[key]=[round(a-b,3) for a,b in zip(k[key],parent['from'])]
        parent.setdefault('children',[]).append(k)
def named(*prefixes):return [p for p in parts if any(p['name'].startswith(q) for q in prefixes)]
def wings(x,y,z0,z1,length,inner,outer,tip,mk):
    """Two-part wings. Spread flat in the model, folded against the body by the idle animation."""
    for i in range(2):
        s=str(i)
        mk('wing'+s,x,y,z1 if i else z0-inner,length,.8,inner,[x+length/2,y+.4,z1 if i else z0])
        w=parts[-1]
        mk('hand'+s,x+.7,y+.05,z1+inner if i else z0-inner-outer,length*tip,.7,outer,[x+length/2,y+.8,z1+inner if i else z0-inner])
        under(w,[parts[-1]])
def rot(x=0,y=0,z=0,**more):return dict(rotationX=x,rotationY=y,rotationZ=z)|more
def animations(drop,look=True,fold=84):
    """idle: wings folded and looking around. fly: flapping. die: fallen on its side."""
    def pose(a,b,**more):return {'wing0':rot(-a),'wing1':rot(a),'hand0':rot(-b),'hand1':rot(b)}|more
    folded=pose(fold,-172)
    def anim(code,n,end,frames):return dict(name=code,code=code,quantityframes=n,onActivityStopped='EaseOut',onAnimationEnd=end,keyframes=[dict(frame=f,elements=e) for f,e in frames])
    turns=[(0,0),(30,0),(38,32),(70,32),(80,-28),(112,-28),(120,0)]
    return [anim('idle',150,'Repeat',[(f,folded|{'head':rot(y=t)}) for f,t in turns]),
        anim('fly',12,'Repeat',[(0,pose(-38,-14)),(5,pose(30,22)),(8,pose(8,34))]),
        anim('die',10,'Hold',[(0,folded|{'body':rot(offsetX=0,offsetY=0,offsetZ=0)}),(9,folded|{'body':rot(88,offsetX=0,offsetY=-drop,offsetZ=0)})])]
def clips(speed=1):
    c=[dict(code='idle',animation='idle',animationSpeed=.5,blendMode='Average',triggeredBy=dict(defaultAnim=True)),
       dict(code='fly',animation='fly',animationSpeed=speed,blendMode='Average',easeInSpeed=8,easeOutSpeed=8),
       dict(code='die',animation='die',animationSpeed=1.2,blendMode='Average',weight=10,easeOutSpeed=0)]
    return c
for name in ['owl','squirrel']:
    owl=name=='owl'
    parts=[]
    if owl:
        box('body',4,2,4,10,7,8,1)
        box('breast',3,2.3,4.6,7,4,6.8,2)
        box('head',1,5,3,6,8,10,0)
        box('beak',-.8,6,7.4,1.7,2,1.2,4)
        box('train',14,4,5,5,1.5,6,0)
        for i in range(2):
            s=str(i)
            box('disk'+s,.4,6,3.6+i*4.4,1,6.3,4.4,2)
            box('eye'+s,0,8,4.8+i*4.4,.6,2.2,2,3)
            box('shine'+s,-.1,9.3,5.1+i*4.4,.2,.55,.55,2)
            box('foot'+s,5,.5,5+i*4,3,1.5,1.6,4)
        head=[p for p in parts if p['name']=='head'][0]
        under(head,named('beak','disk','eye','shine'))
        wings(4.6,8,4,12,9,5.2,5.6,.85,lambda n,x,y,z,w,h,d,pivot:box(n,x,y,z,w,h,d,0 if n.startswith('hand') else 1,pivot))
        under(parts[0],parts[1:])
    else:
        box('body',4,1,5.5,8,5,5,5)
        box('bib',3.8,1,6,5,3,4,2)
        box('head',1,4,5.3,5,4,5.4,6)
        box('nose',.2,4.6,7,1,1,2,3)
        for i in range(2):
            s=str(i)
            box('ear'+s,3.5,8,5.6+i*3.8,1.5,2.5,1,7)
            box('eye'+s,2,5.6,5.2+i*5,1.1,1.3,.6,3)
            box('paw'+s,2.9,-.02,6+i*3,2,2,1,7)
            box('leg'+s,8,-.02,5.2+i*3.6,3,3,2,6)
        box('tail',11,2,6,4,10,4,7,[11,2,8])
        tail=parts[-1]
        box('curl',-3,7,-.5,6,4,5,6)
        tail['children']=[parts.pop()]
        box('tip',-4,6,0,2,4,4,2)
        tail['children'].append(parts.pop())
        under([p for p in parts if p['name']=='head'][0],named('nose','ear','eye'))
        under(parts[0],parts[1:])
    parts[0]['attachmentpoints']=[dict(code='Center',posX=4,posY=3,posZ=2.5)]
    frames=[]
    for f,k in [(0,1),(8,-1)]:
        frames.append(dict(frame=f,elements={'tail':rot(z=k*9)}))
    anims=animations(3) if owl else [dict(name='idle',code='idle',quantityframes=16,onActivityStopped='EaseOut',onAnimationEnd='Repeat',keyframes=frames),
        dict(name='die',code='die',quantityframes=10,onActivityStopped='EaseOut',onAnimationEnd='Hold',keyframes=[dict(frame=0,elements={'body':rot(offsetX=0,offsetY=0,offsetZ=0)}),dict(frame=9,elements={'body':rot(88,offsetX=0,offsetY=-1,offsetZ=0)})])]
    save('shapes/entity/'+name,dict(textureWidth=64,textureHeight=32,textures=dict(pelt='owlwood:entity/pelt'),elements=parts,animations=anims))
    hp=6 if owl else 3
    spawn=dict(tryOnlySurface=True,insideBlockCodes=['game:air','game:tallgrass-*'],groupSize=dict(avg=1,var=0))
    conditions=dict(worldgen=dict(**spawn,TriesPerChunk=dict(avg=.025 if owl else .08,var=0)),runtime=dict(**spawn,group='neutral',chance=.002 if owl else .005,maxQuantity=1 if owl else 4),climate=dict(minForestOrShrubs=.25,minTemp=-10,maxTemp=30))
    client=dict(renderer='Shape',shape=dict(base='owlwood:entity/'+name),textures=dict(pelt=dict(base='owlwood:entity/pelt')),behaviors=[dict(code='interpolateposition')],animations=clips(1.6) if owl else [dict(code='idle',animation='idle',animationSpeed=.45,blendMode='Average',triggeredBy=dict(defaultAnim=True)),clips()[2]])
    server=dict(behaviors=[dict(code='health',currenthealth=hp,maxhealth=hp),dict(code='deaddecay',hoursToDecay=12)],spawnconditions=conditions)
    save('entities/'+name,{'class':'OwlwoodAnimal','code':name,'tags':['animal','huntable','habitat-land'],'weight':1,'hitboxSize':dict(x=.55 if owl else .38,y=.75 if owl else .48),'eyeHeight':.55 if owl else .35,'client':client,'server':server,'drops':[dict(type='item',code='owlwood:owlskin',quantity=dict(avg=1,var=0))] if owl else []})
save('itemtypes/owlskin',dict(code='owlskin',creativeinventory=tabs(),texture=dict(base='owlwood:item/owlskin')))
(root/'textures/item').mkdir(exist_ok=True,parents=True)
skin=Image.new('RGBA',(16,16))
for y,width in enumerate([0,3,4,4,3,5,6,7,7,7,6,4,3,3,2,0]):
    for x in range(8-width,8+width):
        col=2 if abs(x-7.5)<width*.48 else 1 if abs(x-7.5)<width-.8 else 0
        if y==3 and x in [6,9] or y>5 and (x+2*y)%7==0:col=0
        skin.putpixel((x,y),im.getpixel((col*16+x,y))+(255,))
skin.save(root/'textures/item/owlskin.png')
save('recipes/grid/stuffedowl',dict(ingredientPattern='O,G,S',width=1,height=3,
    ingredients={k:dict(type='item',code=c,quantity=n) for k,c,n in [('O','owlwood:owlskin',1),('G','game:drygrass',4),('S','game:stick',2)]},
    output=dict(type='block',code='owlwood:stuffedowl',quantity=1)))
parts=[]
box('stake',7,0,7,2,5,2,0)
box('perch',4,4,6.5,8,1,3,1)
box('body',4.5,4.9,5,7,7,6,1)
box('bib',5.5,5.5,4.6,5,6,1,2)
box('head',4,10,4,8,6,7,0)
box('bill',7.5,11,3,1,1.5,1,4)
for i in range(2):
    box('wing'+str(i),3.9+6.7*i,5.4,5.3,1.5,5.2,6,0)
    box('face'+str(i),4.5+i*3.5,10.5,3.5,3.5,5,1,2)
    box('eye'+str(i),5.5+3.5*i,12,3.1,1.5,2,.5,3)
    box('glint'+str(i),5.7+3.5*i,13.2,3,.5,.5,.3,2)
    box('claw'+str(i),5.5+3.5*i,5,5.8,1.5,.7,2,4)
save('shapes/block/stuffedowl',dict(textureWidth=64,textureHeight=32,textures=dict(pelt='owlwood:entity/pelt'),elements=parts))
bounds=dict(x1=.25,x2=.75,y1=0,y2=1,z1=.18,z2=.75)
save('blocktypes/stuffedowl',dict(code='stuffedowl',entityClass='OwlwoodGardenOwl',blockMaterial='Wood',
    creativeinventory=tabs(),drawtype='json',shape=dict(base='owlwood:block/stuffedowl'),
    textures=dict(pelt=dict(base='owlwood:entity/pelt')),sideopaque={'all':False},sidesolid={'all':False},
    lightabsorption=0,resistance=.6,collisionbox=bounds,selectionbox=bounds))
exec(Path('haven.py').read_text())
info=json.loads(Path('modinfo.json').read_text())
release=Path('releases')/f"AvianHaven_m{info['version']}_VS1.23.0-rc.1.zip"
release.parent.mkdir(exist_ok=True)
with zipfile.ZipFile(release,'w',zipfile.ZIP_DEFLATED) as z:
    z.write('modinfo.json');z.write('LICENSE','LICENSE.txt')
    dll=f"AvianHaven.{info['version']}.dll"
    z.write('bin/Release/net10.0/'+dll,dll)
    for p in sorted(root.rglob('*')):
        if p.is_file():z.write(p)
print(release)
