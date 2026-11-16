from pathlib import Path
import re
import uuid

root = Path(__file__).resolve().parents[1]
def guid(): return uuid.uuid4().hex
def meta(path):
    p = root / path
    m = Path(str(p) + '.meta')
    if m.exists(): return re.search(r'guid: (\w+)', m.read_text()).group(1)
    value = guid()
    m.write_text(f'fileFormatVersion: 2\nguid: {value}\n')
    return value

script = meta('Assets/Script/TowerScript/BombTower.cs')
meta('Assets/Script/TowerScript/BombProjectile.cs')
meta('Assets/Art/BombTower')
def texture(name, ppu):
    path = f'Assets/Art/BombTower/{name}.png'
    value = meta(path)
    Path(str(root / path) + '.meta').write_text(f'''fileFormatVersion: 2
guid: {value}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  textureSettings:
    filterMode: 0
    wrapU: 1
    wrapV: 1
  nPOTScale: 0
  maxTextureSize: 2048
  spriteMode: 1
  spriteMeshType: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  textureCompression: 0
  spriteSheet:
    sprites: []
    spriteID: {guid()}
    internalID: 0
    nameFileIdTable: {{}}
''')
    return value
tower = texture('BombTower', 720)
bomb = texture('Bomb', 128)
source = (root / 'Assets/pref/Tower/BuffTower.prefab').read_text()
chunks = re.split(r'(?=--- !u!)', source)
# Remove the buff-specific glow and pulse; keep its existing health bar and range renderer.
remove = set()
# Determine the complete objects by names rather than relying on generated component IDs.
for chunk in chunks:
    if re.search(r'm_Name: (CrystalGlow|AuraPulse)\n', chunk):
        remove.add(re.search(r'&([0-9]+)', chunk).group(1))
        remove.update(re.findall(r'component: \{fileID: (\d+)\}', chunk))
result = ''
for chunk in chunks:
    match = re.match(r'--- !u!\d+ &(\d+)', chunk)
    if match and match.group(1) in remove: continue
    result += chunk
for value in remove:
    result = result.replace(f'  - {{fileID: {value}}}\n', '')
result = result.replace('BuffTower', 'BombTower').replace('BuffEmitter', 'BombLauncher')
result = result.replace('bd4fe93057616a249ad1c1a4de5e5809', tower)
result = result.replace('7480ebe0f7c99a0469f00fd597059edb', script)
result = result.replace('  Range: 4\n  Damage: 0\n  Interval: 1', '  Range: 5\n  Damage: 25\n  Interval: 1.5')
result = re.sub(r'  damageBonus:.*?  coreGlow:.*?\n', f'''  explosionRadius: 1.5
  flightDuration: 0.65
  arcHeight: 1.2
  damageType: 0
  firePoint: {{fileID: 0}}
  rangeCircle: {{fileID: 0}}
  bombSprite: {{fileID: 21300000, guid: {bomb}, type: 3}}
  explosionSprite: {{fileID: 21300000, guid: 7a786851b6e3ae04981dbdccbc3dd81a, type: 3}}
''', result, flags=re.S)
range_id = next(re.search(r'&(\d+)', c).group(1) for c in chunks if 'm_Name: AuraRange\n' in c)
result = result.replace('rangeCircle: {fileID: 0}', f'rangeCircle: {{fileID: {range_id}}}')
result = result.replace('m_Name: AuraRange', 'm_Name: AttackRange')
prefab = root / 'Assets/pref/Tower/BombTower.prefab'
prefab.write_text(result)
meta('Assets/pref/Tower/BombTower.prefab')
# Every local reference must point to an existing serialized object.
ids = set(re.findall(r'^--- !u!\d+ &(\d+)', result, re.M))
for reference in re.findall(r'\{fileID: (\d+)\}', result):
    assert reference == '0' or reference in ids, reference
assert 'BuffTower' not in result
print('BombTower prefab and sprite imports validated.')
