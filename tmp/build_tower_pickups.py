from pathlib import Path
import re, uuid, json

folder = Path('Assets/pref/Material')
template = (folder/'기본타워청사진.prefab').read_text(encoding='utf-8')
settings = [
    ('LaserTower','레이저타워청사진','레이저 타워','직선 레이저로 경로의 적들을 공격합니다.', '5f32602778ead98478073b360956b1b9'),
    ('BuffTower','버프타워청사진','버프 타워','범위 안 아군 타워의 공격력을 높입니다.','bd4fe93057616a249ad1c1a4de5e5809'),
    ('BombTower','폭탄타워청사진','폭탄 타워','폭탄을 던져 착탄 지점 주변의 적에게 범위 피해를 줍니다.','460a566abac94144b9813df51c6b538b')]
def guid(path):
    return re.search(r'^guid: (\w+)',Path(str(path)+'.meta').read_text(),re.M).group(1)
def root_id(path):
    chunks = re.split(r'(?=--- !u!)',path.read_text())
    transform = next(c for c in chunks if c.startswith('--- !u!4 ') and 'm_Father: {fileID: 0}' in c)
    return re.search(r'm_GameObject: \{fileID: (\d+)\}',transform).group(1)
for name,filename,title,description,sprite in settings:
    data_path = folder/'TowerData'/f'{name}.asset'
    data = data_path.read_text()
    tower = Path('Assets/pref/Tower')/f'{name}.prefab'
    preview = Path('Assets/pref/Tower')/f'{name}Preview.prefab'
    fields = {'itemName':json.dumps(title,ensure_ascii=True),
        'icon':f'{{fileID: 21300000, guid: {sprite}, type: 3}}',
        'description':json.dumps(description,ensure_ascii=True),
        'towerPrefab':f'{{fileID: {root_id(tower)}, guid: {guid(tower)}, type: 3}}',
        'previewPrefab':f'{{fileID: {root_id(preview)}, guid: {guid(preview)}, type: 3}}'}
    for key,value in fields.items():
        data = re.sub(r'^  '+key+r':.*$',lambda m:'  '+key+': '+value,data,flags=re.M)
    data_path.write_text(data,encoding='utf-8')
    pickup = re.sub(r'^  m_Name: .*$',lambda m:'  m_Name: '+json.dumps(filename,ensure_ascii=True),template,count=1,flags=re.M)
    pickup = re.sub(r'^  itemData: .*$',lambda m:f'  itemData: {{fileID: 11400000, guid: {guid(data_path)}, type: 2}}',pickup,flags=re.M)
    pickup = pickup.replace('  amount: 1\n','  amount: 1\n  showTowerAcquisition: 1\n')
    path = folder/f'{filename}.prefab'
    assert not path.exists()
    path.write_text(pickup,encoding='utf-8')
    Path(str(path)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    print(name + ' pickup and data connected')
path = Path('Assets/Script/Inventory/TowerAcquisitionPopup.cs.meta')
if not path.exists(): path.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')
