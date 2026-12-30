import json,zipfile
from pathlib import Path
with zipfile.ZipFile('AvianHaven_0.3.0.zip') as z:
    assert z.testzip() is None
    assert b'Avian test inventory' not in z.read('Owl.dll')
    files={n:json.loads(z.read(n)) for n in z.namelist() if n.endswith('.json')}
    codes={o['code'] for n,o in files.items() if '/itemtypes/' in n or '/blocktypes/' in n}
    entities=[o for n,o in files.items() if '/entities/' in n]
    assert len(entities)==13
    for o in entities:
        if o['code']!='squirrel':assert 'spawnconditions' not in o['server']
    for n,o in files.items():
        if '/recipes/grid/' in n:
            for entry in [o['output'],*o['ingredients'].values()]:
                if entry['code'].startswith('owlwood:'):assert entry['code'][8:] in codes,entry
        if '/entities/' in n or '/blocktypes/' in n:
            ref=o.get('client',o)['shape']['base'][8:]
            assert 'assets/owlwood/shapes/'+ref+'.json' in files,ref
        if '/shapes/' in n:
            for texture in o['textures'].values():
                assert 'assets/owlwood/textures/'+texture[8:]+'.png' in z.namelist(),texture
            names=[e['name'] for e in o['elements']]
            for a in o.get('animations',[]):
                for frame in a['keyframes']:assert set(frame['elements'])<=set(names)
    print(len(files),'JSON files verified')
