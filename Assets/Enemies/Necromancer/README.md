# 네크로맨서 — 2웨이브 중간 보스

TestScene 순서: 스켈레톤 → 켄타우로스 → 고스트 → 네크로맨서 1마리.

Assets/pref/Necromancer.prefab의 Enemy 컴포넌트에서 설정합니다.

- Health / Max Health: 1200. 함께 변경합니다.
- Attack Damage: 12 / Attack Interval: 1.4초.
- Move Speed: 0.65. Transform Scale: 1.8.
- Trait Type: Summon.
- Summon Prefabs: 스켈레톤, 좀비. 목록 중 무작위 선택. 목록이 비어 있으면 Summon Prefab 사용.
- Summon Count: 2마리 / Summon Interval: 6초. 첫 소환도 이 시간 후 시작.
- Summon Spawn Delay: 0.25초. 한 무리의 적이 겹쳐 나오지 않도록 순차 소환.
- Max Living Summons: 6마리. 이 보스가 소환한 생존 개체 수 기준.
- 소환수는 소환 지점부터 현재 경로를 따라 이동하고 기존 적과 동일하게 공격합니다.
- 보스 및 소환사 프리팹은 소환 대상에서 제외됩니다.
- 소환 중에는 이동과 기지 공격을 잠시 멈추고 공격 프레임으로 시전합니다.
- 보스 처치 시 추가 소환 중단. 기존 소환수는 남으며 모두 처치해야 웨이브 종료.
- Summon Count 또는 Summon Interval을 0으로 설정하면 소환 중단.

Sprites: 이동/공격 각 6프레임. 공격 프레임을 소환 시전에도 사용.
Source: 생성 원본 시트와 애니메이션 미리보기.

길 끝에서도 공격 시전 애니메이션을 반복하고 공격 프레임에 초록빛 마법을 표시합니다. 기지가 파괴되어도 동작은 계속하며, 실제 피해는 살아 있는 기지에만 적용됩니다.
