import json,zipfile
from pathlib import Path
version=json.loads(Path('modinfo.json').read_text())['version']
def names_in(els):return {e['name'] for e in els}|{n for e in els for n in names_in(e.get('children',[]))}
with zipfile.ZipFile(next(Path('releases').glob(f'*_m{version}_*.zip'))) as z:
    assert z.testzip() is None
    assert b'Avian test inventory' not in z.read(f'AvianHaven.{version}.dll')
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
            names=names_in(o['elements'])
            for a in o.get('animations',[]):
                for frame in a['keyframes']:assert set(frame['elements'])<=names
    print(len(files),'JSON files verified')
