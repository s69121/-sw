# 뱀파이어 — 3웨이브

TestScene의 메두사 다음에 6마리, 2.2초 간격으로 등장합니다.

Assets/pref/Vampire.prefab → Enemy 인스펙터:

- Trait Type: LifeSteal.
- Heal Per Attack: 적중당 체력 회복량. 기본 18, 0이면 회복 중단.
- Health / Max Health: 320 / 320. 함께 조절합니다.
- Move Speed: 1.2 / Attack Damage: 8 / Attack Interval: 1.2초.
- Transform Scale: 1.2. 이동/공격 각 6프레임, 8 FPS, Attack Hit Frame: 3 (0부터 시작).
- 길 끝에서 기지에 실제 피해가 들어간 공격에만 회복 적용. 공격 준비/헛공격/이미 파괴된 대상/공격력 0에는 회복하지 않습니다.
- 회복 후 최대 체력을 넘지 않으며, 체력 바에 즉시 반영합니다. 죽은 적은 회복으로 부활하지 않습니다.
- 추후 원거리 설정으로 바꾸어도 발사 순간이 아닌 투사체 적중 때 회복합니다.
- 감시자 타워는 추후 구현 대상입니다. 첫 조우 설명은 Enemy.TraitDescription에 준비되어 있습니다.

Source: 생성 원본과 애니메이션 미리보기. Sprites: 이동/공격 PNG 프레임 및 Point 필터/무압축 임포트 설정.

걷기는 v2 프레임 4개, 6 FPS로 교체했습니다. 가까운 다리/먼 다리의 지지·통과 자세를 번갈아 사용합니다. 원본과 미리보기는 Source/Vampire_Walk_v2_*에 있습니다. 기존 공격 프레임은 유지하며, 발 기준선과 캔버스는 동일합니다.
