# 마왕 — 최종 보스

3웨이브: 메두사 8 → 뱀파이어 6 → 마왕 1마리.

Assets/pref/DemonKing.prefab → Enemy 인스펙터:

- Role: FinalBoss. 체력이 0이 되면 WaveSystem에 클리어 통지.
- Health / Max Health: 3600 / 3600. 함께 조절.
- Attack Damage: 25 / Attack Interval: 1.6초.
- Move Speed: 0.55 / Transform Scale: 2.6.
- Walk FPS: 10 / Attack FPS: 4 / Attack Hit Frame: 2 (0부터 시작).
- 이동 8프레임, 공격 4프레임. 원본은 Source, 임포트 PNG는 Sprites.
- 일반 공통 규칙으로 길을 이동하고 도착 시 기지를 공격. 물리 면역, 소환 등 추가 특성 없음.

마왕 등장 시 화면 상단에 전용 체력 바와 현재/최대 체력 표시.
마왕을 실제 공격으로 처치하면 즉시 클리어. 다른 일반 적이 남아 있어도 최종 전투 종료.
웨이브 생성, 적의 이동·공격·소환, 타워 공격과 이동을 중지하고 남은 투사체 제거.
기지 피해를 잠가 클리어 이후 추가 피해 방지. 금색 GAME CLEAR 아트와 승리 안내가 서서히 나타남.
씬 언로드/단순 오브젝트 삭제는 승리로 처리하지 않음. 이미 기지가 파괴된 경우 승리 처리하지 않음.
Time.timeScale을 변경하지 않으며, 장면을 다시 로드하면 초기 상태로 돌아감.

WaveSystem의 Show Final Boss Health Bar / Show Game Clear Screen으로 표시 여부 설정.
클리어 상태는 WaveSystem.IsCleared로 조회. 감시자용 설명은 Enemy.TraitDescription.

걷기 v2: 8프레임/10 FPS, 한 주기 0.8초. 모든 걷기 프레임에 같은 배율을 적용하고 뿔의 수평 위치와 발 기준선을 맞췄습니다. Source/DemonKing_Walk_v2_Preview.gif에서 원본 애니메이션을 볼 수 있습니다.
