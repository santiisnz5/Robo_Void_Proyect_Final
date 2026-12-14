#!/usr/bin/env python3
"""Static asset and sector-input checks. Procedural routes are exercised in Unity PlayMode."""
from pathlib import Path
import argparse, json, re, sys, wave
try:
    import yaml
except ImportError:
    raise SystemExit('Falta PyYAML: python -m pip install pyyaml')
ROOT = Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--unity-data',type=Path,help='Opcional: Editor/Data para resolver GUID de paquetes oficiales.')
parser.add_argument('--package',type=Path,action='append',default=[],help='Paquete oficial adicional, p.ej. Input System.')
args=parser.parse_args()
checks=0;warnings=[];errors=[]
def check(value,message):
    global checks
    checks+=1
    if not value:errors.append(message)
def unity_documents(path):
    text=path.read_text(encoding='utf-8-sig')
    cleaned=re.sub(r'^%.*\n','',text,flags=re.M)
    cleaned=re.sub(r'^--- !u!\d+ &-?\d+(?: stripped)?', '---',cleaned,flags=re.M)
    return list(yaml.safe_load_all(cleaned))
def meta_guid(path):
    m=re.search(r'^guid: ([a-f0-9]{32})$',path.read_text(errors='replace'),re.M)
    return m.group(1) if m else None
local={}
for p in (ROOT/'Assets').rglob('*'):
    if p.name.startswith('.') or p.name.endswith('.meta'):continue
    meta=Path(str(p)+'.meta');check(meta.is_file(),'Falta meta: '+str(p.relative_to(ROOT)))
    if meta.is_file():
        g=meta_guid(meta);check(g is not None,'GUID invalido: '+str(meta));check(g not in local,'GUID repetido: '+str(meta));local[g]=p
external={}
package_roots=list(args.package)
if args.unity_data:package_roots.append(args.unity_data/'Resources/PackageManager/BuiltInPackages')
for folder in package_roots:
    for p in folder.rglob('*.meta'):
        g=meta_guid(p)
        if g:external[g]=p
unresolved=set()
for p in list((ROOT/'Assets').rglob('*')) + list((ROOT/'ProjectSettings').rglob('*')):
    if p.name.startswith('.') or p.suffix not in ('.unity','.prefab','.asset','.mat','.meta'):continue
    s=p.read_text(errors='replace')
    if p.suffix != '.meta':
        try:unity_documents(p)
        except Exception as exc:check(False,'YAML invalido '+str(p)+': '+str(exc))
    for g in re.findall(r'guid:\s*([a-f0-9]{32})',s):
        if g=='0'*32 or g.startswith('0000000000000000'):continue
        if p.suffix=='.meta' and g==meta_guid(p):continue
        if g not in local and g not in external:unresolved.add(g)
    if p.suffix in ('.unity','.prefab','.asset','.mat'):
        ids=re.findall(r'^--- !u!\d+ &(-?\d+)',s,re.M);check(len(ids)==len(set(ids)),'fileID repetido: '+str(p))
        known=set(ids)
        for ref in re.findall(r'\{fileID:\s*(-?\d+)\s*\}',s):check(ref=='0' or ref in known,'Referencia local sin destino: '+str(p)+' '+ref)
if args.unity_data:
    check(not unresolved,'GUID externos sin resolver: '+', '.join(sorted(unresolved)))
else:warnings.append(str(len(unresolved))+' GUID de paquetes requieren --unity-data para comprobar su origen.')
# Validate the current authoritative asset, not the JSON design snapshot.
stages=unity_documents(ROOT/'Assets/_Project/Voxel/Data/StageCatalog.asset')[0]['MonoBehaviour']['stages']
check(len(stages)==4,'No hay cuatro fases')
summary=[]
for number,stage in enumerate(stages,1):
    spawn=stage['spawn']
    check(abs(spawn['x'])<30 and abs(spawn['z'])<30, f'Inicio fuera de límites en fase {number}')
    check(0<=stage['hazardCount']<=8, f'Cantidad de peligros inválida en fase {number}')
    for box in stage['obstacles']:
        check(all(box['size'][axis]>0 for axis in ('x','y','z')), f'Tamaño de cobertura inválido en fase {number}')
    summary.append({'stage':number,'title':stage['title'],'obstacles':len(stage['obstacles']),'hazards':stage['hazardCount']})
for p in (ROOT/'Assets/_Project/Resources/Audio').glob('*.wav'):
    with wave.open(str(p)) as w:
        check(w.getnframes()>0 and w.getframerate()==22050 and w.getnchannels()==1,'Audio invalido: '+p.name)
        check(w.getsampwidth()==2,'Formato PCM incorrecto: '+p.name)
manifest=json.loads((ROOT/'Packages/manifest.json').read_text())
check('com.unity.modules.inputlegacy' not in manifest['dependencies'],'Dependencia invalida inputlegacy')
check(manifest['dependencies'].get('com.unity.render-pipelines.universal')=='17.5.0','Version URP incorrecta')
check(manifest['dependencies'].get('com.unity.inputsystem')=='1.20.1','Version Input System incorrecta')
check(manifest['dependencies'].get('com.unity.test-framework')=='1.7.0','Version Test Framework incorrecta')
controls=json.loads((ROOT/'Assets/_Project/Input/GameControls.inputactions').read_text())
ids=[]
for m in controls['maps']:
    ids.append(m['id']);ids.extend(a['id'] for a in m['actions']);ids.extend(b['id'] for b in m['bindings'])
check(len(ids)==len(set(ids)),'IDs de entrada repetidos')
settings=unity_documents(ROOT/'Assets/_Project/Voxel/Data/PrototypeSettings.asset')[0]['MonoBehaviour']
check(settings['enemyLimit']<settings['enemyPoolSize'],'No queda reserva de enemigo para el jefe')
scene=(ROOT/'Assets/_Project/Scenes/02_VoxelRoguelike.unity').read_text(encoding='utf-8')
check(scene.count('  stageCatalog:')==1,'Referencia ausente o duplicada a StageCatalog')
check(scene.count('  voxelArt:')==1,'Referencia ausente o duplicada a VoxelArtSet')
report={'passed':not errors,'checks':checks,'stages':summary,'errors':errors,'warnings':warnings,'scope':'Static file, asset, wave and sector-input checks. Procedural reachability is tested in Unity.'}
print(json.dumps(report,indent=2,ensure_ascii=False))
sys.exit(0 if not errors else 1)
