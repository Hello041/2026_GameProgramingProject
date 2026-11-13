# 12주차 진행 상황 (2026-11-13 작성)

기준 문서: `Docs/prompts/week12.md`, `Docs/spec.md` 2.2·2.3·3.1·3.4·3.6·3.7·4·6, `Docs/art-plan.md`

## 상태 요약
| 단계 | 내용 | 상태 |
| :--- | :--- | :--- |
| A | 공통 월드 셰이더·조명 전환, 룸 출구(순간이동), 2D 룸 카메라 경계, 플레이어 방향 | 구현, MCP 플레이 확인 완료. 사용자 플레이 확인 대기 |
| B | 데모 레벨 R1~R7(+R8~R9) | 대기 |
| C | 아트(Kenney), 플레이어 모델, 색 규칙·두께 확정 | 대기 |

## 구조 한눈에 보기 (A)
- **조명 전환**: `Game/WorldLit` 셰이더가 전역 값 `_LightingBlend`로 `lerp(텍스처×색, 음영 결과)`. 값은 `DimensionShadows.Apply`가 그림자·SSAO와 같은 순간(투영 전환 0.5초, 리셋은 즉시)에 넣는다. Properties에 `_LightingBlend`를 두지 않는다(머티리얼 값이 전역 값을 가림)
- **셰이더 패스**: ForwardLit(Lambert + `SampleSH` 환경광, 메인 라이트 그림자, SSAO, DBuffer 데칼, 안개), ShadowCaster, DepthOnly, DepthNormals. `_BaseMap`·`_BaseColor`는 URP Lit과 같은 이름. `_DitherFade`는 속성만(13주차)
- **룸 이동 흐름**: `PlayerInteractionSensor` → `RoomExit.Reach` → `GameRoot.TravelThrough` → `Travel` 코루틴
  1. `PlayerController.WalkTo`(kinematic `MovePosition`, 이동 속도)로 출구 방향 `walkDistance`만큼 걷기 + `DimensionMode.StartResetCover(방향)`로 방향성 덮기
  2. 0.3초(덮인 순간): `RunStats.MoveToRoom(도착 룸)` → `ResetAll(Respawn)`(2D 모드·몸·카메라 스냅·그림자·조명, 퍼즐 유지) → `PlaceAndWalk(체크포인트 − 방향 × entranceWalkDistance, 체크포인트)` → `StartResetRelease(방향)`
  3. 조작은 걷기(`IsWalking`)와 풀기(`IsTransitioning`)가 모두 끝나면 돌아온다(늦게 끝나는 쪽, 사용자 결정)
  - 전환·낙하 횟수에 세지 않음(전환 이벤트를 쓰지 않음). `R`은 `CanRoomReset`이 `IsWalking`도 보아 무시. 일시정지는 `WaitForSeconds`·`FixedUpdate`가 멈춰 이어짐. `F2`·[메인으로]·메뉴 [룸 다시 시작]은 `ResetAll`이 `travelRoutine`을 끊는다
- **방향성 격자**: `DimensionMode.CoverDirection`(0 = 플레이어 중심, ±1 = 룸 이동). `DimensionFX.Play`가 ±1이면 파동 중심을 뷰포트 (0.5 ± `travelWaveDistance`, 0.5)에 고정 → 그쪽 화면 끝부터 거의 직선으로 덮고 같은 방향으로 풀린다
- **카메라 경계**: `Room.cameraBounds`(크기 0이면 제한 없음, 씬 뷰 청록색 기즈모). `CameraController.TargetPosition`이 2D 프리셋일 때만 X·Y를 화면 반폭·반높이만큼 안쪽으로 제한, 경계가 화면보다 작은 축은 중앙 고정. 추적·스냅·3D→2D 전환 목표에 적용
- **바라보는 방향**: `PlayerFacing`(Player 루트)이 `LateUpdate`에서 상태를 읽어 `Visual`만 돌린다. 우선순위: 걷기 → 사다리(+Z) → 잡기(`PlayerGrab.GrabDirection`) → 2D 좌우 → 3D 속도 방향(`RotateTowards`, `facingTurnSpeed`). 3D→2D는 전환 시작에 X 부호(`facingSideThreshold` 미만이면 이전 2D 방향)를 정하고 BlendStart(0.3초)까지 회전을 멈춰 격자 아래에서 바뀐다. 리셋 = +X
- **낙하 높이**: `RunStats.FallHeight` = 현재 룸 값만
- **룸 목록 경고**: `RunStats.Awake`에서 `FindObjectsByType<Room>`(활성만) 중 `rooms`에 없는 것을 경고

## 스크립트
| 파일 | 내용 |
| :--- | :--- |
| `Shaders/WorldLit.shader` (새로) | 공통 월드 셰이더 `Game/WorldLit` |
| `Scripts/Core/RoomExit.cs` (새로) | 도착 룸, 방향(±1), 걸어 들어가는 거리 |
| `Scripts/Player/PlayerFacing.cs` (새로) | 겉모습 방향 |
| `Scripts/Core/GameRoot.cs` | `player` 참조, `TravelThrough`/`Travel`, `ResetAll`이 룸 이동도 끊음, `R`은 걷는 중 무시 |
| `Scripts/Core/Room.cs` | `entranceWalkDistance`, `cameraBounds`, 기즈모 |
| `Scripts/Core/RunStats.cs` | `FallHeight` 현재 룸만, `MoveToRoom`, 미등록 룸 경고 |
| `Scripts/Camera/CameraController.cs` | 2D 룸 경계 제한 |
| `Scripts/Camera/CameraPreset.cs` | `OrthographicSize` 공개 |
| `Scripts/Dimension/DimensionMode.cs` | `CoverDirection`, 리셋 덮기·풀기에 방향 인자 |
| `Scripts/Dimension/DimensionTransitionConfig.cs` | `travelWaveDistance`(기본 10) |
| `Scripts/FX/DimensionFX.cs` | 방향성 파동 |
| `Scripts/FX/DimensionShadows.cs` | `_LightingBlend` 전환 (이름은 씬 연결 유지를 위해 그대로) |
| `Scripts/Player/PlayerController.cs` | `WalkTo`/`PlaceAndWalk`/`Walk`, `IsWalking`, `WalkDirection`, `MoveInput`, 고정 조건에 걷기, 조회 직후 고정되면 이번 물리 프레임 중단 |
| `Scripts/Player/PlayerGrab.cs` | `GrabDirection` 공개 |
| `Scripts/Player/PlayerMovementConfig.cs` | `facingTurnSpeed`(720°/s), `facingSideThreshold`(0.2) |
| `Scripts/Player/PlayerInteractionSensor.cs` | `RoomExit` 조회 |

## 에디터 작업
### MCP
- 머티리얼 8개(`M_World_Red`, `M_Altar_Yellow`, `M_Mover_Orange`, `M_Pushable`, `M_Switch_A`, `M_Switch_B`, `M_Ladder_Wood`, `M_Portal`) 셰이더 → `Game/WorldLit`, 색 유지
- `Player.prefab`: `Visual/FacingMarker`(노란 작은 큐브, 콜라이더 없음, Player 레이어, 임시 — C단계에서 삭제), 루트에 `PlayerFacing`(visual·player·grab·config·transition 연결)
- 씬: Player 인스턴스 `PlayerFacing.dimensionMode` 오버라이드, `GameRoot.player` 연결
- 씬: `TestRooms`(X 1000~) — `Room_T1`(순서 100, 낙하 −10, 경계 없음, 체크포인트 (1002,1,0), `RoomExit_T1` (1022,1,0) 트리거 1×3×2 → T2, +X, 1.5 m), `Room_T2`(순서 101, 낙하 −6, 입구 거리 2, 체크포인트 (1102,1,0), 경계 중심 (1112,5) 크기 26×12). 각 룸에 바닥(Z 0)과 뒤쪽 발판(Z +4, 높이 1.5). `RunStats.rooms`에 T1·T2 추가
- 씬 저장, 파일에 값 남은 것 확인

### 사람
- 없음

## 확인 결과 (MCP, 플레이 모드)
- 3D 상태로 T1 출구 → 1.5 m 걸어 들어감(1021.8 → 1023.3) → T2 (1100)에 놓이고 체크포인트 (1102)까지 걸어 나옴. 모드 2D, `_LightingBlend` 0, 현재 룸 T2, 파동 중심 (10.5, 0.5), 전환 횟수 1 그대로
- T2 카메라: (1109.66, 5.00) — 경계 왼쪽 끝에 붙음, 세로는 경계 높이 = 화면 높이라 중앙 고정
- T2에서 낙하: 낙하 높이 −6으로 판정, 낙하 1, T2 체크포인트로
- 덮는 중 `RestartGame`(F2 경로): 즉시 시작 위치, 걷기·전환 해제, 늦게 순간이동되지 않음
- 덮는 중 일시정지: 위치·룸 그대로 멈춤 → 계속하기 후 T2 도착까지 이어짐
- 3D 화면: 윗면·옆면 밝기 차, 발밑 그림자 표시 / 2D 화면: 모든 면 같은 색. 표시 큐브가 +X를 봄
- 콘솔 오류·경고 없음(미등록 룸 경고 없음)

## 명세·프롬프트와 다르게 한 부분
- 그레이박스 머티리얼은 프롬프트에 9개로 적혀 있지만 실제 목록은 8개(스위치 A/B 포함)
- 덮인 순간의 처리를 따로 만들지 않고 낙하 리스폰과 같은 `ResetAll(Respawn)`을 재사용(명세 2.2에 반영)

## 알려진 제약
- 3D 바라보는 방향은 Rigidbody 속도 기준이라, 밀어내는 이동 오브젝트에 옆으로 밀리면 그쪽으로 돈다
- 테스트로 T1에 가려면 플레이 중 Player 위치를 직접 옮겨야 한다(그레이박스와 이어져 있지 않음)
- 작업 중 Unity가 새 스크립트 `PlayerFacing.cs`를 컴파일 목록에 넣지 않는 문제가 한 번 있었다(파일 이름을 바꿨다 되돌려 해결)

## 남은 일
- A단계 사용자 플레이 확인
- B단계: 데모 레벨, 룸 추가 절차 정리
- C단계: 아트, `FacingMarker` 삭제
