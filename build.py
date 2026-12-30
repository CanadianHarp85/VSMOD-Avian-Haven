from pathlib import Path
import json,random,zipfile
from PIL import Image
random.seed(37)
root=Path('assets/owlwood')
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
            box('wing'+s,5,7,12 if i else -7,10,1.6,11,1,[6,7,12 if i else 4])
            children=[]
            for j in range(4):
                length=5-j*.8
                box('pin'+s+str(j),j*2.5,0,11 if i else -length,2.4,1,length,0)
                children.append(parts.pop())
            parts[-1]['children']=children
    else:
        box('body',4,1,5.5,8,5,5,5)
        box('bib',3.8,1,6,5,3,4,2)
        box('head',1,4,5.5,5,4,5,6)
        box('nose',.2,4.6,7,1,1,2,3)
        for i in range(2):
            s=str(i)
            box('ear'+s,3.5,8,5.6+i*3.8,1.5,2.5,1,7)
            box('eye'+s,2,5.6,5.2+i*5,1.1,1.3,.6,3)
            box('paw'+s,3,0,6+i*3,2,2,1,7)
            box('leg'+s,8,0,5+i*4,3,3,2,6)
        box('tail',11,2,6,4,10,4,7,[11,2,8])
        tail=parts[-1]
        box('curl',-3,7,-.5,6,4,5,6)
        tail['children']=[parts.pop()]
        box('tip',-4,6,0,2,4,4,2)
        tail['children'].append(parts.pop())
    parts[0]['attachmentpoints']=[dict(code='Center',posX=4,posY=3,posZ=2.5)]
    frames=[]
    for f,k in [(0,1),(8,-1)]:
        def rot(x=0,z=0):return dict(rotationX=x,rotationY=0,rotationZ=z)
        frames.append(dict(frame=f,elements={'wing0':rot(k*32),'wing1':rot(-k*32)} if owl else {'tail':rot(z=k*9)}))
    anim=dict(name='idle',code='idle',quantityframes=16,onActivityStopped='EaseOut',onAnimationEnd='Repeat',keyframes=frames)
    save('shapes/entity/'+name,dict(textureWidth=64,textureHeight=32,textures=dict(pelt='owlwood:entity/pelt'),elements=parts,animations=[anim]))
    hp=6 if owl else 3
    spawn=dict(tryOnlySurface=True,insideBlockCodes=['game:air','game:tallgrass-*'],groupSize=dict(avg=1,var=0))
    conditions=dict(worldgen=dict(**spawn,TriesPerChunk=dict(avg=.025 if owl else .08,var=0)),runtime=dict(**spawn,group='neutral',chance=.002 if owl else .005,maxQuantity=1 if owl else 4),climate=dict(minForestOrShrubs=.25,minTemp=-10,maxTemp=30))
    client=dict(renderer='Shape',shape=dict(base='owlwood:entity/'+name),textures=dict(pelt=dict(base='owlwood:entity/pelt')),behaviors=[dict(code='interpolateposition')],animations=[dict(code='idle',animation='idle',animationSpeed=1 if owl else .45,blendMode='Average',triggeredBy=dict(defaultAnim=True))])
    server=dict(behaviors=[dict(code='health',currenthealth=hp,maxhealth=hp),dict(code='deaddecay',hoursToDecay=12)],spawnconditions=conditions)
    save('entities/'+name,{'class':'OwlwoodAnimal','code':name,'tags':['animal','huntable','habitat-land'],'weight':1,'hitboxSize':dict(x=.55 if owl else .38,y=.75 if owl else .48),'eyeHeight':.55 if owl else .35,'client':client,'server':server,'drops':[dict(type='item',code='owlwood:owlskin',quantity=dict(avg=1,var=0))] if owl else []})
save('itemtypes/owlskin',dict(code='owlskin',creativeinventory={'general':['*']},texture=dict(base='owlwood:item/owlskin')))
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
box('body',4.5,5,5,7,7,6,1)
box('bib',5.5,5.5,4.6,5,6,1,2)
box('head',4,10,4,8,6,7,0)
box('bill',7.5,11,3,1,1.5,1,4)
for i in range(2):
    box('wing'+str(i),4+6.5*i,5.5,5,1.5,5,6,0)
    box('face'+str(i),4.5+i*3.5,10.5,3.5,3.5,5,1,2)
    box('eye'+str(i),5.5+3.5*i,12,3.1,1.5,2,.5,3)
    box('glint'+str(i),5.7+3.5*i,13.2,3,.5,.5,.3,2)
    box('claw'+str(i),5.5+3.5*i,5,5.8,1.5,.7,2,4)
save('shapes/block/stuffedowl',dict(textureWidth=64,textureHeight=32,textures=dict(pelt='owlwood:entity/pelt'),elements=parts))
bounds=dict(x1=.25,x2=.75,y1=0,y2=1,z1=.18,z2=.75)
save('blocktypes/stuffedowl',dict(code='stuffedowl',entityClass='OwlwoodGardenOwl',blockMaterial='Wood',
    creativeinventory={'general':['*']},drawtype='json',shape=dict(base='owlwood:block/stuffedowl'),
    textures=dict(pelt=dict(base='owlwood:entity/pelt')),sideopaque={'all':False},sidesolid={'all':False},
    lightabsorption=0,resistance=.6,collisionbox=bounds,selectionbox=bounds))
exec(Path('haven.py').read_text())
with zipfile.ZipFile('AvianHaven_0.3.0.zip','w',zipfile.ZIP_DEFLATED) as z:
    z.write('modinfo.json')
    z.write('bin/Release/net10.0/Owl.dll','Owl.dll')
    for p in root.rglob('*'):
        if p.is_file():z.write(p)
