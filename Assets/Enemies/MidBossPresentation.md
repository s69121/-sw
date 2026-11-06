# 중간 보스 등장 연출 및 지속 이펙트

Giant.prefab / Necromancer.prefab / DemonKing.prefab의 Mid Boss Effects 컴포넌트에서 설정합니다.

- Show Entrance: 등장 시 전투 일시정지와 보스 카드 표시.
- Entrance Title / Subtitle: 카드 제목과 부제. 프로젝트에 포함한 Noto Sans KR로 한국어 표시.
- Entrance Duration: 거인 3.2초, 네크로맨서 3.4초, 마왕 3.8초.
- Effect Color: 거인 붉은 주황, 네크로맨서 초록.
- Show Aura: 발밑 도트 고리 및 상승 입자 표시.
- Aura Radius / Height: 고리 반경과 입자가 올라가는 높이 (보스 로컬 좌표).
- Ring Particles / Rising Particles: 생성 입자 수. 플레이 시작 전에 설정.
- Pixel Size / Orbit Speed: 입자 크기와 회전 속도. 크기는 플레이 시작 전에 설정.

WaveSystem이 해당 적을 생성한 직후 연출을 시작하고 완료 후 스폰 간격을 이어갑니다.
보스는 경로 시작점에 배치되며, 등장 동안 공격과 피해가 막힙니다.
Time.timeScale을 잠시 0으로 설정해 전투와 상태 이상 타이머를 함께 정지합니다.
UI와 등장 중 보스 이펙트만 실제 시간으로 재생합니다.
끝나면 진입 직전 시간 배율을 복원합니다. 시퀀스/웨이브 비활성화와 장면 종료 시에도 복원합니다.
전투 재개 후 보스 이펙트는 게임 시간에 따라 움직이며, 보스와 함께 제거됩니다.
마왕도 한국어 등장 카드를 표시하며, 기존 전용 체력 바 및 클리어 연출을 유지합니다.
