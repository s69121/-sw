# 메두사 — 3웨이브

TestScene의 3웨이브 첫 적: 8마리, 2초 간격. 2웨이브의 보스 및 소환수를 모두 처치한 뒤 WAVE 3 알림 후 등장합니다.

Assets/pref/Medusa.prefab → Enemy 인스펙터:

- Health / Max Health: 240 / 240 (함께 수정).
- Move Speed: 1.1 / Attack Damage: 0 / Attack Interval: 1.2초.
- Trait Type: TowerStun.
- Effect Duration: 타워 기절 시간, 기본 2초. 0이면 눈빛 비활성화.
- Gaze Range: 4. 사거리 안의 활성 타워 중 가장 가까운 타워 선택.
- Gaze Min Interval / Gaze Max Interval: 5~8초 사이 무작위. 첫 발사에도 적용.
- Gaze Speed: 12. 눈빛이 도착한 시점에 기절 적용.
- Gaze Origin Offset: 눈 위치 (로컬 좌표). 왼쪽을 보면 X 반전.
- 이동 도중 잠시 멈추어 눈빛 시전 후 경로 이동 재개. 사거리 내 타워가 없으면 다음 발사 시점까지 이동.
- 기절한 타워는 회색빛으로 표시되고 공격을 중단합니다. 지속 시간 종료 후 정상 공격 재개.
- 중복 적중 시 남은 기절 종료 시각을 갱신하며 지속 시간을 단순 합산하지 않습니다.
- 옮기는 중인 타워는 눈빛 대상에서 제외합니다.
- 길 끝에서도 사거리 안의 타워에만 기절 눈빛을 발사합니다. 타워와 기지에 체력 피해를 주지 않습니다.

감시자 타워는 추후 구현 대상입니다. 첫 조우 특성 안내에 사용할 설명은 Enemy.TraitDescription에 노출되어 있습니다.

Sprites: 이동/공격 각 6프레임. 공격 프레임으로 눈빛 시전도 표시.
3웨이브 시작 이미지는 Assets/Resources/UI/Wave3Title.png. 기존 은색 금속 픽셀 및 무작위 도트 등장/소멸 연출 사용.
