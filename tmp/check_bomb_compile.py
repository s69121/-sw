from pathlib import Path
root = Path(__file__).resolve().parents[1]
rsp = root / 'Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp'
lines = []
for line in rsp.read_text(encoding='utf-8-sig').splitlines():
    if line.startswith(('-out:', '-refout:', '/analyzer:', '-analyzer:', '/additionalfile:', '-additionalfile:')):
        continue
    path = line.strip('"')
    if path.endswith('.cs') and not (root / path).exists():
        moved = root / 'Assets/Script/TowerScript' / Path(path).name
        if moved.exists(): line = '"' + moved.relative_to(root).as_posix() + '"'
    lines.append(line)
for path in ('Assets/Script/TowerScript/BombTower.cs', 'Assets/Script/TowerScript/BombProjectile.cs',
             'Assets/Script/Inventory/TowerAcquisitionPopup.cs'):
    if path not in [line.strip('"') for line in lines]:
        lines.append(f'"{path}"')
lines.append('-out:"tmp/BombCompile.dll"')
(root / 'tmp/BombCompile.rsp').write_text('\n'.join(lines), encoding='utf-8')
