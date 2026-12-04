# 12주차 진행 상황 (2026-11-13 작성)

기준 문서: `Docs/prompts/week12.md`, `Docs/spec.md` 2.2·2.3·3.1·3.4·3.6·3.7·4·6, `Docs/art-plan.md`

## 상태 요약
| 단계 | 내용 | 상태 |
| :--- | :--- | :--- |
| A | 공통 월드 셰이더·조명 전환, 룸 출구(순간이동), 2D 룸 카메라 경계, 플레이어 방향 | 완료, 사용자 확인 통과. 커밋 `1d08ed15` |
| B | 데모 레벨 R1~R7(+R8~R9) | Stage 1(R1~R3) 커밋 `86a4d192`, Stage 2(R4~R5) 커밋 `962892a3`, Stage 3(R6~R7) 커밋 `426e653a`. **B단계 Stage 3까지 완료, Stage 4 보류**(출구 포탈은 R7 끝 그대로). R1~R7 사용자 플레이 확인 대기. 룸 이동 연출 다듬기(2026-11-17) 완료 |
| C | 아트(Kenney), 플레이어 모델, 색 규칙·두께 확정 | 브랜치 `art/kenney-owlet`: Owlet 스프라이트, Kenney 배치용 프리팹·`TerrainChunk` 도구, 견본 룸 L1 완료(2026-11-24). **레벨 배치는 사람이 에디터에서 직접**(아래 "룸 추가 절차") |

## 다음에 이어 할 일 (2026-11-17)
1. **R1~R7 플레이 확인**(사용자): Stage 1·2·3 확인 항목. 점프 거리가 빡빡하거나 막히는 곳이 있으면 수치 조정
   - R6: 3D에서 F2→L(Z 6 m)·F2→F3(X 10 m)가 막히는지, L이 올라온 뒤 2D로 이어 건너지는지
   - R7: 2D로 지나가며 S1을 밟아도 2D 화면이 그대로인지, M이 Z+4로 온 뒤 3D로 주머니 P에 들어가지는지, O가 내려간 뒤 2D로 Bp를 건너는지
   - 제단·스위치 받침(높이 0.15 m)이 2D·3D로 걸어 오를 때 걸리지 않는지, 받침 위에서 스위치가 한 번만 눌리는지, R5 F2 끝에서 F3·F4로 3D 대각선 점프가 막히는지
   - MCP 자동 확인은 Unity 창에 포커스가 없으면 플레이 모드 프레임이 진행되지 않아 못 한다
2. C단계(아트 적용). Stage 4(R8~R9)는 보류
   - 배치를 다시 손볼 때 출구 바닥 높이와 다음 룸 입구 바닥 높이를 맞춘다(아래 "룸 이동 연출 다듬기"의 남은 문제)
3. 결정 대기: R2 착시 판자를 얇은 판자로 만들어 모양으로 단서를 주는 방식, R3에서 3D로 끝까지 못 가게 막은 구성(사용자가 "일단 만들어 보고 확인"하기로 함)

## 구조 한눈에 보기 (A)
- **조명 전환**: `Game/WorldLit` 셰이더가 전역 값 `_LightingBlend`로 `lerp(텍스처×색, 음영 결과)`. 값은 `DimensionShadows.Apply`가 그림자·SSAO와 같은 순간(투영 전환 0.5초, 리셋은 즉시)에 넣는다. Properties에 `_LightingBlend`를 두지 않는다(머티리얼 값이 전역 값을 가림)
- **셰이더 패스**: ForwardLit(Lambert + `SampleSH` 환경광, 메인 라이트 그림자, SSAO, DBuffer 데칼, 안개), ShadowCaster, DepthOnly, DepthNormals. `_BaseMap`·`_BaseColor`는 URP Lit과 같은 이름. `_DitherFade`는 속성만(13주차)
- **룸 이동 흐름**: `PlayerInteractionSensor` → `RoomExit.Reach` → `GameRoot.TravelThrough` (코루틴 없음, 격자 연출 없음)
  1. 출구는 2D 카메라 경계 밖이라 플레이어가 화면 밖으로 다 나간 뒤 닿는다
  2. 닿는 순간 `RunStats.MoveToRoom(도착 룸)` → `ResetAll(Respawn)`(2D 모드·몸·카메라 스냅·그림자·조명, 퍼즐 유지) → `CameraController.SlideIn(방향)` → `PlayerController.PlaceAndWalk(넘어온 쪽 경계 끝 − 방향 × 몸 반지름, 체크포인트 X, 슬라이드 시간)`. 걷는 높이는 출구에 닿은 순간의 플레이어 Y(도착 룸 바닥에 선 높이보다 낮으면 그 높이, `PlayerBody.StandingY`). 바닥보다 높으면 다 걸은 뒤 떨어진다
  3. 슬라이드: 스냅 위치에서 넘어온 쪽으로 한 화면 떨어진 곳에서 시작해 `roomSlideTime`(0.5초) 동안 SmoothStep으로 제자리. 플레이어는 화면 밖에서 슬라이드가 끝날 때까지 기다렸다가 이동 속도(5 m/s)로 걸어 들어온다(1.9 m ≈ 0.4초, 합계 약 0.9초). 걷는 동안 kinematic·입력 차단, 끝나면 조작 복귀
  - 걷는 길이는 체크포인트 위치로 정한다(데모 룸은 경계 왼쪽 끝 + 1.5 m → 1.9 m ≈ 0.4초). 경계가 없는 룸(T1)은 걷지 않고 체크포인트에 바로 선다
  - 전환·낙하 횟수에 세지 않음. `R`은 걷는 동안 무시. `F2`·메뉴는 `OnReset`이 걷기를 끊는다
- **카메라 경계**: `Room.cameraBounds`(크기 0이면 제한 없음, 씬 뷰 청록색 기즈모). `CameraController.TargetPosition`이 2D 프리셋일 때만 X·Y를 화면 반폭·반높이만큼 안쪽으로 제한, 경계가 화면보다 작은 축은 중앙 고정. 추적·스냅·3D→2D 전환 목표에 적용
- **바라보는 방향**: `PlayerFacing`(Player 루트)이 `LateUpdate`에서 상태를 읽어 `Visual`만 돌린다. 우선순위: 걷기 → 사다리(+Z) → 잡기(`PlayerGrab.GrabDirection`) → 2D 좌우 → 3D 속도 방향(`RotateTowards`, `facingTurnSpeed`). 3D→2D는 전환 시작에 X 부호(`facingSideThreshold` 미만이면 이전 2D 방향)를 정하고 BlendStart(0.3초)까지 회전을 멈춰 격자 아래에서 바뀐다. 리셋 = +X
- **낙하 높이**: `RunStats.FallHeight` = 현재 룸 값만
- **룸 목록 경고**: `RunStats.Awake`에서 `FindObjectsByType<Room>`(활성만) 중 `rooms`에 없는 것을 경고

## 스크립트
| 파일 | 내용 |
| :--- | :--- |
| `Shaders/WorldLit.shader` (새로) | 공통 월드 셰이더 `Game/WorldLit` |
| `Scripts/Core/RoomExit.cs` (새로) | 도착 룸, 방향(±1) |
| `Scripts/Player/PlayerFacing.cs` (새로) | 겉모습 방향 |
| `Scripts/Core/GameRoot.cs` | `cameraController`·`player` 참조, `TravelThrough`(이동 → 슬라이드 → 걸어 들어오기) |
| `Scripts/Core/Room.cs` | `cameraBounds`, 기즈모 |
| `Scripts/Core/RunStats.cs` | `FallHeight` 현재 룸만, `MoveToRoom`, 미등록 룸 경고 |
| `Scripts/Camera/CameraController.cs` | 2D 룸 경계 제한, 룸 이동 슬라이드(`SlideIn`, `SlideTime`) |
| `Scripts/Camera/CameraPreset.cs` | `OrthographicSize` 공개 |
| `Scripts/Dimension/DimensionTransitionConfig.cs` | `roomSlideTime`(기본 0.5) |
| `Scripts/FX/DimensionShadows.cs` | `_LightingBlend` 전환 (이름은 씬 연결 유지를 위해 그대로) |
| `Scripts/Player/PlayerController.cs` | `WalkTo`/`PlaceAndWalk`(대기 시간)/`Walk`, `IsWalking`, `WalkDirection`, `MoveInput`, `BodyRadius`, `StandingY`, 고정 조건에 걷기, 고정을 풀 때 속도 0, 조회 직후 고정되면 이번 물리 프레임 중단 |
| `Scripts/Player/PlayerBody.cs` | `StandingY`(아래 바닥에 선 높이) |
| `Scripts/UI/RoomResetGauge.cs` | R 게이지가 플레이어 위치를 따라감 |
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

## B단계 Stage 1 (R1~R3, 배치 완료, 사용자 플레이 확인 대기)
- 위치: `Demo/Room_R1`(X 2000), `Room_R2`(2200), `Room_R3`(2400). 순서 1·2·3, 낙하 −6, 입구 2 m, 출구 걸어 들어가기 1.5 m, 경계 세로 Y −2 ~ 10
- R1: Z 0만. 틈 2·3·2.5 m, 단차 1·1.5 m
- R2: 높이 4 m 단(B)을 사다리로 오름 → Z +4 얇은 판자(C)가 B·D 사이 8 m를 2D에서 이어 줌
- R3: 진입 제단(Z 0) → Z 0 벽 W(높이 4)를 3D로 Z +4 F2로 돌아감 → 출구 제단(Z +4, x 2417) → 2D에서 Z −4 F3 착시로 F4 → 출구 포탈(임시, Stage 2에서 R4 출구로 교체). 3D로는 F2에서 F3·F4에 닿지 못함(5 m 이상)
- 스위치 대응표: Stage 1에는 스위치 없음
- 씬 정리: `Greybox`·`TestRooms` 부모째 비활성, `RunStats.rooms` = [R1, R2, R3], Player 시작 위치 (2003, 1, 0)
- 배경: 그레이박스의 `Background`(푸른 판, 콜라이더 없음)를 룸마다 복사해 Z 15에 둠(C단계에서 숲으로 교체)
- 확인: 배치·저장·시작 위치·경고 없음까지 MCP로 확인. 이동·점프·사다리·제단 풀이는 Unity 창에 포커스가 없어 프레임이 진행되지 않아 확인하지 못함

## B단계 Stage 2 (R4~R5, 배치 완료, 사용자 플레이 확인 대기)
- 위치: `Demo/Room_R4`(X 2600), `Room_R5`(2800). 순서 4·5, 낙하 −6, 입구 2 m, 경계 세로 Y −2 ~ 10
- R3 끝 임시 포탈 → `RoomExit`(2438.5, 2, 0 → R4). 포탈은 R5 끝 (2844.5, 1, 0)으로 옮김. `RunStats.rooms` = [R1 … R5]
- **R4** ("보이면 막힌다"): Z 0 바닥 F1(x 2600~2618), 진입 제단 2605, Z +4 벽 W_Back(x 2610, 높이 −2~4), 출구 제단 2614(Z 0), 사다리 2617.4 → 윗단 U(x 2618~2640, 윗면 4), `RoomExit` 2638 → R5. 경계 중심 (2620, 4) 40×12
  - 풀이: 2D에서 W에 막힘 → 3D로 Z 0 그대로 W 옆을 지나감 → 3D에서는 U(4 m)를 못 오름 → 출구 제단에서 2D → 사다리 → 출구
- **R5** (3D 스위치 → 문): F1 Z 0(x 2800~2812), 진입 제단 2806, F2 Z +4(x 2810~2826), 출구 제단 (2813, Z +4, 문 왼쪽), 문 Door_R5 (2817, Z 0, 1×6×2), 스위치 (2823, Z +4), F3_Illusion Z −4(x 2826~2832), F4 Z 0(x 2832~2846), 포탈. 경계 중심 (2823, 4) 46×12
  - 풀이: 2D에서 문에 막힘 → 3D로 F2를 따라 문 너머 스위치 → 문이 열림 → 3D로는 F3·F4에 못 감(Z 틈 6 m, X 틈 6 m) → 출구 제단에서 2D → 문 통과 → 착시 F3 → 포탈
  - 2D로 문을 지난 뒤 스위치(x 2823)를 지나면 다시 눌려 문이 뒤에서 닫힌다. 진행에 지장이 없어 그대로 두기로 함(사용자 확인)
- 스위치 대응표

| 스위치 | 대상 | A → B | 시간 |
| :--- | :--- | :--- | :--- |
| Switch_R5 (Z +4, x 2823) | Door_R5 | (2817, 1, 0) → (2817, 7, 0), 위로 6 m | 1초, 밀어냄 끔 |

- **제단 받침 변경**(사용자 요청, Z 파이팅): 제단 `Body`가 y −1.07~0.09로 바닥에 묻혀 앞뒤 면이 바닥 면과 같은 평면에서 깜빡였다. 데모 제단(R3~R5) `Body`를 바닥 위 받침 y 0~0.15(로컬 위치 y 0.075, 크기 2.2×0.15×2)로 바꿈. 트리거는 그대로. 그레이박스 제단은 그대로
- **스위치 받침**(같은 요청): Switch_R5 `Visual`을 y 0~0.15 받침(크기 1.5×0.15×1.8)으로 키우고, 제단 `Body`처럼 `World` 레이어 + BoxCollider를 붙임(보이는 것 = 밟히는 것). 누름 트리거(y −0.05~0.25)는 그대로라 받침 위에 서도 안에 있음. 그레이박스 스위치는 그대로
- 확인: 배치·저장·저장된 파일·시작할 때 경고 없음까지 MCP로 확인. 풀이 플레이는 사용자 확인 대기

## B단계 Stage 3 (R6~R7, 배치 완료, 사용자 플레이 확인 대기)
- 만든 방법: `Room_R5`를 복제해 오브젝트를 옮기고 크기를 바꿈(룸 안 참조는 복제본끼리 연결됨). 바닥은 두께 2 m(윗면 0)
- R5 끝 포탈 → `RoomExit`(2844.5, 2, 0 → R6). R6 끝 `RoomExit`(3044.5, 2, 0 → R7). 포탈은 R7 끝 (3248.5, 1, 0). `RunStats.rooms` = [R1 … R7]
- **R6** (X 3000, 순서 6, 경계 중심 (3024, 4) 48×12): F1 Z 0(3000~3014), 진입 제단 3006, 벽 W Z 0(3013~3014, 높이 0~4), F2 Z +4(3008~3020), Switch_R6 3015.5, 출구 제단 3018.5(Z +4), Lift_R6 Z −4(3020~3030, 두께 1), F3 Z 0(3030~3048)
  - 풀이: 2D에서 W에 막힘 → 3D로 F2를 따라 W 뒤 스위치 → L이 윗면 −10에서 0으로 올라옴 → 출구 제단에서 2D → L 착시 다리 → 출구
  - 막은 지름길: 3D에서 F2→L Z 6 m, F2→F3 X 10 m, F1→L X 6 m. A 위치의 L(−10)은 낙하 판정(−6)보다 아래라 떨어져도 그 위에 갇히지 않음
  - 출구 제단에서 왼쪽으로 걸으면 스위치가 다시 눌려 L이 내려간다(R5 문과 같은 경우, 그대로 둠)
- **R7** (X 3200, 순서 7, 경계 중심 (3226, 4) 52×12): F1 Z 0(3200~3210), 진입 제단 3205, F2 Z +4(3208~3216), Switch_R7a 3213, ZMover_R7(3216~3222, Z −4 → +4), WL Z 0(3222~3223, −2~4, 고정), 주머니 P Z +4(3222~3229), Switch_R7b 3224.5, 출구 제단 3227(Z +4), Blocker_R7 Z 0(3229~3230, −2~4), Bp_Illusion Z −4(3229~3237), F3 Z 0(3237~3252)
  - 풀이: 2D에서 WL에 막힘 → 3D로 F2의 S1 → M이 Z +4로 와서 F2·P 연결 → WL 뒤 주머니 P의 S2 → O가 내려감 → 출구 제단에서 2D → P → Bp(착시) → F3 → 포탈
  - 막은 지름길: 3D에서 M 없이 F2→P X 6 m, A 위치 M은 F1과 X 6 m·F2와 Z 6 m, P→Bp Z 6 m, P→F3 X 8 m. 2D에서 주머니는 WL·O(4 m) 사이라 S2는 3D에서만 밟힘
  - S1은 2D로 지나가며 밟힐 수 있다(Z 이동이라 2D 화면은 그대로 → "Z 이동은 2D를 바꾸지 않는다"를 보여 줌, 사용자 확인)
  - 갇힘 방지: 주머니 안에 S2와 출구 제단이 함께 있음
- 스위치 대응표

| 스위치 | 대상 | A → B | 시간 |
| :--- | :--- | :--- | :--- |
| Switch_R6 (Z +4, x 3015.5) | Lift_R6 | (3025, −10.5, −4) → (3025, −0.5, −4), 윗면 −10 → 0 | 2초, 밀어냄 끔 |
| Switch_R7a (Z +4, x 3213) | ZMover_R7 | (3219, −1, −4) → (3219, −1, 4) | 1.5초, 밀어냄 끔 |
| Switch_R7b (Z +4, x 3224.5) | Blocker_R7 | (3229.5, 1, 0) → (3229.5, −13, 0), 14 m 아래로 | 2초, 밀어냄 끔 |

- 확인: 배치·참조(체크포인트, 스위치→대상, 출구 도착 룸, 룸 목록)·저장된 파일·플레이 시작할 때 경고 없음까지 MCP로 확인. 풀이 플레이는 사용자 확인 대기

## 룸 이동 연출 다듬기 (2026-11-17, 플레이 피드백 반영)

### 최종 동작
1. 출구(`RoomExit`)는 2D 카메라 경계 오른쪽 끝 + 1.3 m에 있어, 플레이어가 화면 밖으로 다 나간 뒤 닿는다
2. 닿는 순간(격자 연출 없음) 도착 룸으로 옮기고 낙하 리스폰과 같은 리셋(2D, 퍼즐 유지)
3. 카메라가 넘어온 쪽으로 한 화면 떨어진 곳에서 `roomSlideTime`(0.5초) 동안 먼저 밀려 들어온다
4. 슬라이드가 끝나면 플레이어가 넘어온 쪽 경계 바로 밖에서 체크포인트까지 이동 속도로 걸어 들어온다(1.9 m ≈ 0.4초). 걷는 높이는 출구에 닿은 순간의 Y(도착 룸 바닥에 선 높이보다 낮으면 그 높이). 기다리고 걷는 동안 kinematic·입력 차단, 끝나면 조작 복귀

### 과정 (피드백 → 변경)
| 순서 | 피드백 | 변경 | 결과 |
| :--- | :--- | :--- | :--- |
| 1 | 출구 끝에 조금만 닿아도 넘어가 어색함 | 출구를 카메라 경계 밖(+1.3 m)으로, 마지막 바닥을 경계 밖 3 m까지 늘림(MCP) | 유지 |
| 2 | 걸어 나오기 시간이 화면 전환과 달라 어색함 | 걸어 나오기를 풀기 시간에 맞춤 → 그래도 어색해 걸어 나오기 삭제 | 걸어 나오기 삭제 |
| 3 | 화면 전환까지 없애고 자연스럽게 이어지게 | 격자 연출 삭제, 룸 배치를 잇는 대신 카메라 슬라이드 선택(사용자 선택) | 슬라이드 유지 |
| 4 | 기존 격자를 섞을 수 없는지 | 덮기 → 순간이동 → 슬라이드 + 같은 방향 풀기 | 6에서 되돌림 |
| 5 | 너무 바로 넘어감 | 덮인 채 0.4초 머문 뒤 풀기와 슬라이드 | 6에서 되돌림 |
| 6 | 카메라가 먼저 가고 플레이어가 뒤따르는 느낌 / 격자는 빼고 걷기만 | 격자 다시 삭제, 화면 밖에서 걸어 들어오기 추가 | 유지 |
| 7 | 카메라와 플레이어 사이 간격이 없음 | 슬라이드가 끝난 뒤 걷기 시작 | 유지 |
| 8 | 걸어 들어오는 길이를 줄이고 싶음 | 룸별 거리 값을 넣었다가, 사용자 제안대로 체크포인트를 당기는 방식으로 바꿈: R1~R7 체크포인트를 경계 왼쪽 끝 + 1.5 m로(MCP) | 체크포인트 이동 |
| 9 | 걸어 들어온 뒤 체크포인트보다 더 나감 | kinematic `MovePosition` 속도가 남는 것으로 보고 고정을 풀 때 속도 0 | 유지 |
| 10 | R 게이지가 플레이어가 아닌 화면 중앙에 뜸 | 게이지가 플레이어 위치 + `worldOffset`(0, 1, 0)을 따라감. `viewCamera`·`target` 연결(MCP) | 유지 |
| 11 | 걷는 높이를 출구에 닿은 순간의 Y로 | 출구 Y로 걷되 도착 룸 바닥보다 낮으면 선 높이로 | 유지 |

### 코드에서 정리된 것
- 삭제: `Room.entranceWalkDistance`, `RoomExit.walkDistance`(출구 너머 걸어 들어가기), 방향성 격자(`DimensionMode.CoverDirection`, `DimensionFX` 방향성 파동, `DimensionTransitionConfig.travelWaveDistance`)
- 추가: `CameraController.SlideIn`/`SlideTime`, `DimensionTransitionConfig.roomSlideTime`, `GameRoot.cameraController`, `PlayerController.PlaceAndWalk`의 대기 시간, `PlayerController.BodyRadius`/`StandingY`, `PlayerBody.StandingY`, `RoomResetGauge.viewCamera`/`target`/`worldOffset`
- `DimensionTransitionConfig.asset`의 `travelWaveDistance: 16`(사용자 조정값)은 필드가 없어져 쓰지 않는다. 에셋을 다음에 저장할 때 사라진다. 격자 크기 16·격자선 0.3도 사용자가 직접 바꾼 값이다(명세 30 px·0.35와 다름)

### 남은 문제
- 출구 바닥 높이와 다음 룸 입구 바닥 높이가 다르다. 걷는 높이가 출구 Y라, 높은 출구에서 넘어오면 공중으로 걸어 들어와 체크포인트에서 떨어진다. 나중에 배치할 때 맞춘다

| 출구 | 출구 바닥 | 다음 룸 입구 바닥 |
| :--- | :--- | :--- |
| R1 → R2 | 1.5 | 0 |
| R2 → R3 | 4 | 0 |
| R4 → R5 | 4 | 0 |
| R3 → R4, R5 → R6, R6 → R7 | 0 | 0 |

- 슬라이드가 시작될 때 새 룸 경계 왼쪽(배경판 밖) 빈 배경이 잠깐 보이고, 3D에서 넘어오면 원근 → 직교가 가림 없이 바뀐다
- 경계가 없는 룸(T1)은 걷지 않고 체크포인트에 바로 선다
- 플레이 확인은 사용자가 하며 피드백을 줬다. MCP로는 컴파일·참조·저장된 파일까지만 확인

## 수정 이력
- 2026-11-13: A단계 커밋 `1d08ed15`, Stage 1(R1~R3) 배치
- 2026-11-16: Stage 1 커밋 `86a4d192`. Stage 2(R4~R5) 배치, R3 임시 포탈 → R4 `RoomExit`, 포탈 R5 끝으로 이동. 제단 `Body`(R3~R5)와 Switch_R5 `Visual`을 바닥 위 받침(높이 0.15 m)으로 바꿔 Z 파이팅 해결
- 2026-11-17: Stage 2 커밋 `962892a3`. Stage 3(R6~R7) 배치, R5 끝 포탈 → R6 `RoomExit`, 포탈 R7 끝으로 이동
- 2026-11-17: 룸 이동 연출 다듬기(아래 절). 출구를 화면 밖으로, 격자 연출 제거, 카메라 슬라이드 + 걸어 들어오기, 체크포인트 당김, R 게이지 위치 수정
- 2026-11-27: C단계 커밋 `bf4bc6a5`. 실루엣 수정(Override Mode Material), 포탈 파티클, 잔디 테두리 2배, 제단·포탈 확정, 배경·화살표 추후로 명세 6장 이동
- 2026-12-01: 섬 허브(`Room_Hub_Islands`, `Island`·`SmallPad` 프리팹, `M_K_Mid_Ground`)를 시험 배치했다가 취소하고 모두 삭제. `RunStats.rooms`에서 빼고, 허브 리스폰 규칙 문서도 원래대로("마지막으로 지나간 입구 앞"). `Room_Hub` 다시 활성(테스트용 순서 0·플레이어 위치는 섬 작업 전과 같음)
- 2026-12-01: 허브 배경 다시(피드백: 2D에서 배경과 바닥이 구분 안 됨). `Room_Hub/Background` = 테두리 없는 평판 땅 2장(Y −2.5, 콜라이더 없음) + 키 큰 나무 3종(`Deco_TreeHigh`·`Pine`·`Tree`, 1.2~1.8배) 무리 448그루, 모두 `Materials/M_Background`(WorldLit, 텍스처 없음, 어두운 저채도 청록 0.13·0.22·0.27) 하나, 그림자 끔, Batching Static. 낮은 바위·덤불 없음. `Room_Hub/Midground` = 광장 뒤(Z 13~29) 잔디 계단 2단(Y −1, −2, 콜라이더 끔) + 작은 나무·바위·풀 무리 69개(`M_K_Mid_Platformer/Forest` = 원래 색 × 0.68~0.72), 가장 높은 점 Y −0.15. 2D 확인: 중간층 켬/끔 렌더 비교 9곳 모두 차이 0픽셀. 씬 전체 Lighting: Linear Fog 켬(색 0.70·0.80·0.88, 50~150 m), 하늘 `Materials/M_Sky`(기본 Procedural 복사, 땅 색 = 안개 색)
- 2026-12-01: 허브 지형 앞면(흙 띠, 바닥 ~ 잔디선 0.4 m 아래)에 Forest `rocks-high/low/ramp` 26개를 `Plaza/Decor`(25)·`Pier_2/Decor`(1)에 박음(4~8 m 간격, 큰 돌 + 작은 돌 1~2, 크기·Y 회전·좌우 반전 무작위, 큰 돌은 흙 띠 절반 이하, 콜라이더·그림자 없음, Batching Static, `M_K_Decor_Rock` = Forest × 0.8). `Pier_1·3` 앞면은 광장 안에 묻혀 안 보이고 `SwitchPad_2`·`Wall_Start`는 흙 띠가 없거나 좁아 제외. Polybrush 정리: `Plaza/Body`·`Room_L1/C_Step15/Body`의 `PolybrushMesh`를 지우고 원래 생성 메시로 되돌림
- 2026-12-01: `Game/WorldLit`에 `_SIDE_SHADE` 옵션(옆면을 월드 Y `_SideShadeTop` 아래로 `_SideShadeRange`에 걸쳐 `_SideShadeStrength`까지 어둡게, 2D·3D 공통, 기본 꺼짐). `M_K_Hub_Terrain`(= `M_Kenney_Platformer` 복사, 켬: 시작 Y 0·범위 3·세기 0.5)을 허브 지형 6개(`Plaza`·`Pier_1~3`·`SwitchPad_2`·`Wall_Start`)에만 적용
- 2026-12-01: 이동 오브젝트·잠금 문 색이 바닥 옆면(갈색)과 같아 묻힘 → `M_K_Moving`(흑백 팔레트 × 자주) 새로 만들어 `Mover` 프리팹·씬 9개에 적용
- 2026-12-01: 이동 오브젝트·허브 잠금 문 겉모습을 Kenney `block-moving-large`로(사용자 요청, 주황이라 역할 색 유지, 파랑 `block-moving-blue`는 압력판과 겹쳐 제외). `Settings/TerrainChunkTiles_Moving`(테두리 0.1 m 위·아래 유지, `edgeKeep` 0.25)을 `Mover` 프리팹·씬의 이동 오브젝트 7개·`LockDoor_1~3`에 연결, 겉모습 머티리얼 `M_Kenney_Platformer`. `TerrainChunkTiles.bottomKeep`(아래 테두리 유지, 0 = 기존 잔디와 같음) 추가. 압력판 색 연두 → 파랑(흑백 팔레트 × 파랑, 원래 팔레트 × 파랑은 보라로 탁해짐), `Visual` 0.1 m 올림
- 2026-12-01: `CameraPreset_2D.distance` 20 → 40. 허브 광장의 깊은 제단(Z +8)에서 2D로 돌아오면 카메라(플레이어 Z − 20)가 광장 바닥(Z −13~13) 안에 들어가 바닥 앞면이 그려지지 않았음. 직교라 화면은 그대로(안개 꺼짐). 명세 3.1·CLAUDE.md 8절 값도 고침
- 2026-12-01: 룸 이동 시 걷는 높이를 출구 Y → 도착 룸 체크포인트 아래 바닥 높이 + 출구에서 뛰어 있던 높이(출구 바닥 기준, 0 이상)로 바꿈(`GameRoot.TravelThrough`). 출구·입구 바닥 높이가 달라도 높이 차만큼 뜨지 않음(위 "룸 이동 연출 다듬기" 11번과 "남은 문제" 첫 항목 해결)
- 2026-11-24: C단계 시작(브랜치 `art/kenney-owlet`). 아트 결정 = Kenney Platformer + Mini Forest 로우폴리 지형(큰 덩어리 배치) + Owlet 스프라이트. Owlet 적용, Kenney 복사·머티리얼, `TerrainChunk` 도구, `Prefabs/Level/` 프리팹, Demo 비활성·견본 룸 L1, 문서(CLAUDE.md 3절, spec 2.1-7·3.6·3.7) 정리. 레벨 배치는 이후 사람이 직접

## C단계: Kenney 지형 + Owlet (2026-11-24, 브랜치 `art/kenney-owlet`)

### 가져온 파일
- `art-test/lowpoly`: `Docs/spec.md`, `Docs/art-plan.md`, `Docs/prompts/week12.md`(색 방침 반영본)
- `art-test/pixel`: `PlayerAnimatorParams.cs`, `PlayerSpriteBillboard.cs`, `SilhouetteCutout.shader`, `WorldLit.shader`(알파 클립·스텐실·`_WORLD_TILE` 추가), `Art/Owlet/`(.controller, .anim 5개), `Docs/art-test/animation-guide.md`. `Player.prefab`·`PC_Renderer.asset`은 가져오지 않고 MCP로 같은 설정만 맞춤. pixel의 실험용 `SpriteQuad`·`M_PX_Owlet`은 뺌

### 캐릭터
- `Player.prefab`: `Visual` 캡슐 MeshRenderer 끔, `FacingMarker` 비활성, `Visual/Sprite`(Player 레이어, 로컬 (0, −1, 0), 스케일 1.25): SpriteRenderer(`Sprite-Unlit-Default`, 그림자 끔, `Owlet_Monster_Idle_4_0`) + Animator(`Owlet`) + `PlayerSpriteBillboard` + `PlayerAnimatorParams`. 스프라이트 시트는 `Assets/ThirdParty/TinyMonsters/2 Owlet_Monster/` 원본 참조
- 씬 Player 인스턴스: `PlayerSpriteBillboard.viewCamera` = Main Camera (오버라이드, 정상)
- `PC_Renderer`의 실루엣 Render Objects: Queue Transparent, Override Mode Shader(`Game/SilhouetteCutout`), 이름 `PlayerSilhouette`(pixel 브랜치 파일과 같음)
- 발 위치: 스프라이트 피벗이 아래 끝, 모든 프레임 발이 0번째 줄(달리기만 1 px 들썩임). 플레이 측정 바닥 윗면 0.000 = 캡슐 아래 0.000 = 스프라이트 아래 0.000 → Y 보정 없음

### 에셋·머티리얼
- Kenney 복사(`AssetDatabase.CopyAsset`, 새 GUID): `Art/Kenney/Platformer/`(block-grass-large·long·기본, button-square, crate-strong, flowers·flowers-tall, plant, stones, grass, mushrooms, tree, tree-pine + `Textures/colormap.png`), `Art/Kenney/Forest/`(rocks-high·low·ramp, platform, ladder, flag, tree, tree-high, patch-grass, plant, stones, tent, fence + `Textures/colormap.png`). FBX 머티리얼은 키트별 머티리얼로 리맵, 콜라이더 생성 끔
- `Materials/Kenney/`(모두 `Game/WorldLit`): `M_Kenney_Platformer`, `M_Kenney_Forest`(원래 색), 역할 색 곱하기 `M_K_Mover_Grass`·`M_K_Mover_Rock`(주황빛 빨강), `M_K_Pushable`(밝은 주황), `M_K_Altar`(황금), `M_K_Switch_A`·`B`(붉은 계열 / 밝게), `M_K_Portal`(흰색 1.6배), `M_K_Ladder`(원래 색, 지금은 안 씀)

### 배치 도구 `TerrainChunk` (`Scripts/Debug/TerrainChunk.cs`, `TerrainChunkTiles.cs`, `Settings/TerrainChunkTiles.asset`)
- 피벗 = **윗면 왼쪽 끝, Z 가운데**. `Width`·`Height`(1 m 단위)를 바꾸면 루트 World `BoxCollider`(Width × Height × 2)와 겉모습 `Body`(단위 큐브, 콜라이더 없음)를 같은 크기로 맞추고 `Decorations` 아래 윗면 장식을 다시 놓는다. 외곽 = 콜라이더
- **겉모습 = Kenney `block-grass-large` 메시 하나를 9-slice로 늘림**(사용자 요청). 원본에서 |X|·|Z| > `edgeKeep`(0.7)인 정점은 가장자리까지 거리를 유지(둥근 모서리·잔디 턱), 위쪽 `rimHeight`(0.25 m)는 윗면까지 거리를 유지(잔디 테두리), 나머지만 늘린다. 외곽 = 콜라이더. 머티리얼은 `M_Kenney_Platformer`(원래 팔레트 색)
  - 늘린 메시는 크기별 에셋 `Art/Generated/Chunk_block-grass-large_{W}x{H}x2.asset`으로 저장해 같은 크기끼리 공유(프리팹에서도 참조 가능). 원본 FBX는 Read/Write 켬
  - 바뀐 과정: ① Kenney 블록·돌을 타일처럼 채움 → 2 m마다 이음 자국 ② 상자 하나 + 월드 타일 셰이더 → 이음은 없지만 모서리가 사라짐 ③ 9-slice(현재)
  - 2D에서 잔디 턱이 양 끝에 4 cm 튀어나와 보이고(콜라이더 안), 옆면은 Kenney 그라데이션이 높이만큼 늘어난다
- 셰이더 변경(②에서 추가, 지금은 안 씀, 기본값이면 영향 없음): `_TopEdgeHeight`(윗줄 두께, 기본 1 = pixel 브랜치와 같음), `_TopEdgeOnTop`(켜면 윗면도 윗줄 텍스처)
- 옵션: `Fill To Room Bottom`(소속 룸 카메라 경계 아래 끝까지, 위아래로 옮기면 따라 바뀜), `Top Decoration`(높이 0.2 m 이하 풀·꽃·돌 조각, 콜라이더 없음), `Seed`(장식 배치)
- 덩어리 프리팹은 장식 없이 저장돼 있고, 씬에 놓으면 장식이 인스턴스 추가 오브젝트로 채워진다(프리팹 연결 유지). 장식이 프리팹에 저장된 덩어리만 크기를 바꿀 때 자동 Unpack
- 미사용으로 남은 에셋(삭제 권한이 막혀 남김, 사람이 지워도 됨): `Materials/Kenney/M_K_Mover_Grass.mat`·`M_K_Mover_Rock.mat`·`M_K_Chunk.mat`·`M_K_Chunk_Mover.mat`
- 모든 코드가 `#if UNITY_EDITOR` 안이라 플레이·빌드에서는 아무것도 하지 않고, 채운 결과는 씬에 저장된다. 우클릭 메뉴 `다시 채우기`는 강제로 다시 채움(타일 에셋 값을 바꾼 뒤 등)
- 프리팹 인스턴스에서 크기를 바꾸면 그 덩어리만 자동으로 Unpack한다(덩어리 프리팹은 시작점). Room 프리팹 인스턴스 안에 추가한 덩어리도 된다
- CLAUDE.md 6절 "에디터 확장은 사람이 요청할 때만"의 예외로, 사용자 승인을 받아 만듦

### 프리팹 (`Prefabs/Level/`)
| 프리팹 | 내용 |
| :--- | :--- |
| `TerrainChunk` (8×4), `Chunk_2x2`·`4x2`·`8x2`·`12x4`·`12x6` | 지형 덩어리. 놓은 뒤 크기를 바꿔도 됨 |
| `Mover` | `TerrainChunk`(4×1, 장식 없음) + `M_K_Mover` = 흑백 팔레트(`Textures/colormap_gray.png`, 에디터에서 원본을 흑백으로 바꿔 만듦) × 주황빛 빨강 + Rigidbody(kinematic) + `TriggeredMover`(Door_R5 값 복사, `positionB`는 새로 설정). 문·승강·Z 이동 모두 크기만 바꿔 씀 |
| `Altar` | 루트 Interaction 트리거 2.2×1×2 + `DimensionAltar`, 자식 `Body`(World, 받침 2.2×0.15×2, forest `rocks-low`를 납작하게 + 황금) |
| `Switch` | 루트 Interaction 트리거 + `PuzzleSwitch`(movers 비움, A/B = `M_K_Switch_A/B`), `Visual`(World 받침 1.5×0.15×1.8, `button-square`) |
| `Ladder_4` | 높이 4 m. 트리거 1.2×(높이+1)×2, `ClimbTop` = 위 바닥 + 0.9. `Visual/Model`은 Platformer `ladder-long`(2 m) 하나를 세로로 늘림(×2, 가로 ×2, 판 두께 0.1, Z +0.95). 2026-12-01 Forest `ladder` 1 m 이어 붙이기에서 바꿈. 3 m 이하 짧은 사다리는 `ladder`(1 m) 모델을 늘려 쓴다 |
| `PushableBlock` | 기존 `Prefabs/PushableBlock`과 같은 판정, `Visual`에 `crate-strong`(2×1.5×2) + 밝은 주황 |
| `ExitPortal` | 트리거 1×2×2(중심 피벗), forest `flag` 3배 + `M_K_Portal` |
| `RoomExit` | Interaction 트리거 1×3×2, `destination` 비움 |
| `Room` | `Room`(순서 0, 낙하 −6, 경계 중심 (12, 4) 크기 24×12) + 중첩 `Checkpoint`(로컬 (1.5, 1, 0)) 연결 |
| `Deco/Deco_*` | 배경 장식 11종(나무·소나무·둥근 나무·텐트·울타리·돌기둥·돌·풀·꽃·버섯), 3배 크기, 콜라이더·그림자 없음 |

- 체크포인트는 기존 `Prefabs/Checkpoint` 그대로(Room 프리팹 안에 들어 있음)
- `Switch` 수정: `button-square`는 자식 메시(버튼)가 있어 받침 위로 0.15 m 튀어나왔다 → 자식 포함 범위로 1.5×0.15×1.8에 다시 맞춤. 받침은 원래 색, 버튼(자식)이 `M_K_Switch_A/B`로 바뀐다(`PuzzleSwitch.visual` = 버튼)

### Kenney 전체 에셋 프리팹 (`Prefabs/Level/Kenney/`, 사용자 요청)
- 두 키트 FBX 전부 복사: `Art/Kenney/Platformer/` 153개, `Art/Kenney/Forest/` 22개(키트 머티리얼 리맵, 콜라이더 생성 끔)
- 모델마다 프리팹 하나(모델 프리팹 Variant, 크기 원래대로). 키트별 두 폴더:
  - `Solid/` 40개: World 레이어 + 모델 범위(자식 포함)에 딱 맞춘 BoxCollider. 상자 모양만: `block-*`(경사·곡선·육각·모서리·오버행 제외), crate류, barrel, brick, chest, platform, platform-fortified, spike-block류, pipe, building-platform, bridge, rocks-high, rocks-low
  - `Deco/` 135개: 콜라이더 없음. 경사·곡선 블록, 식물·나무, 울타리, 아이템(코인·열쇠·하트 등), 함정·스프링·레버·문, 캐릭터 등. **기능 없는 겉모습만**
- 쓰는 규칙
  - `Deco/`는 명세 2.3대로 플레이 깊이 밖(가장 뒤 오브젝트 Z + 10 이상)에만. 플레이 깊이 안에 두면 2D에서 밟힐 것처럼 보이는데 밟히지 않는다
  - `Solid/`는 플레이 깊이 안에 둘 수 있지만 Z 두께가 모델 크기(대부분 1 m 이하)라 명세의 "발판·벽 Z 두께 2 m"와 다르다. 3D 경로 설계에 영향 → 길을 막거나 받치는 용도면 `TerrainChunk`를 쓰고, `Solid/`는 작은 장애물·소품 용도로. 점검 항목 2번에서 예외로 표시한다
  - 크기를 바꾸면 찌그러지므로 스케일은 균일하게(예: 2배)만, 콜라이더도 같이 커진다
- 원본에 있는 `Textures/variation-a.png`(platformer 다른 색 팔레트)는 가져오지 않음

### 씬
- `Demo`(R1~R7) 부모째 비활성(지우지 않음). 새 부모 `Levels`
- `Levels/Room_L1`(Room 프리팹, X 4000, 순서 1, 경계 중심 (4012, 4) 24×12, 낙하 −6): 체크포인트 (4001.5, 1, 0), `Ground_A`(4000, 윗면 0, 폭 10, 화면 아래까지), 3 m 틈, `Ground_B`(4013, 윗면 1.5, 폭 14, 화면 아래까지 → 경계 밖 3 m), `Back_C`(4005, 윗면 3, Z +4, 4×2 — 3D 깊이 예시), `ExitPortal`(4021.5, 2.5, 0), 배경 나무 4그루(Z 16~19), 배경판(Z 25)
- `RunStats.rooms` = [L1], Player 시작 위치 (4001.5, 1, 0) → 아래 "시작 튜토리얼"로 바뀜
- 확인(MCP 플레이): 2D에서 Owlet이 L1 바닥에 서고 덩어리·포탈·배경이 보임, 3D 전환 후 스프라이트가 카메라를 향하고 덩어리 Z 두께와 Back_C(Z +4)가 보임. 콘솔 오류 없음
- 견본 확인 중 배경 돌기둥(`Deco_Rocks`)이 2D에서 바닥 돌과 똑같아 보여 틈 위의 발판처럼 읽혀 L1에서 뺌. **돌·바위 장식은 2D에서 덩어리와 겹쳐 보이는 위치에 두지 않는다**

### 시작 튜토리얼 L1~L3 (2026-11-24, 사용자 요청으로 MCP 배치)
모든 바닥 윗면 0(룸 사이 출구·입구 높이 같음), 경계 세로 Y −2 ~ 10, 낙하 −6, 체크포인트 = 경계 왼쪽 끝 + 1.5, 출구 = 경계 오른쪽 끝 + 1.3, 마지막 바닥은 경계 밖 3 m까지. 배경 나무 4그루(Z 16~19) + 배경판(Z 25)

| 룸 | 배울 것 | 배치 (X는 왼쪽 끝, Y는 윗면) |
| :--- | :--- | :--- |
| `Room_L1` (X 4000, 순서 1, 경계 4000~4024) | 이동·점프 | A(4000, 0, 폭 9) + 소품 `crate-strong`(4006) → 틈 2 → B(4011, 1, 폭 4) → C(4015, 2.5, 폭 4, 단차 1.5) → 틈 3 → D(4022, 0, 폭 5) → `RoomExit` 4025.3 → L2 |
| `Room_L2` (X 4200, 순서 2, 경계 4200~4226) | 착시 다리 | A(4200, 0, 폭 8, Z 0) → Z 0 틈 8 m(점프 불가) → `Bridge_Back`(4207, 0, 폭 10, 두께 1, **Z +4**)가 2D에서 틈을 이어 줌 → B(4216, 0, 폭 13) → `RoomExit` 4227.3 → L3 |
| `Room_L3` (X 4400, 순서 3, 경계 4400~4428) | 차원 전환 | A(4400, 0, 폭 10) + `Altar_Entry`(4405, Z 0) → `Wall`(4410, 윗면 4, 폭 1, Z 0) → 3D로 `Back_Path`(4404, 0, 폭 12, 두께 1, **Z +4**, Z 틈 2 m 점프)를 따라 벽 뒤로 → B(4411, 0, 폭 20)의 `Altar_Exit`(4415, Z 0)에서 2D → `ExitPortal`(4424, 1) |

- `RunStats.rooms` = [L1, L2, L3]
- 확인(MCP): L1 2D 화면, L2 틈 위(x 4212)에서 2D로 착시 다리 위에 섬(발 높이 0), L1→L2→L3 룸 출구 이동·슬라이드·걸어 들어오기, 현재 룸 전환. L3 3D 우회 후 출구 제단 도착은 사용자 플레이 중 화면에서 확인
- 제단이 2D에서 잘 안 보여(forest 돌 색 × 황금 = 어두운 갈색) `M_K_Altar`를 흑백 forest 팔레트(`Art/Kenney/Forest/Textures/colormap_gray.png`) × 밝은 황금(1.5, 1.25, 0.35)으로 바꿈
- L1 상자 `Crate`: 0.6 m가 너무 작아 구분이 안 돼(사용자 피드백) 스케일 2.5 → 1.5 × 1.5 × 1.5 m(플레이어 1.6 m 정도, 단차 기준 1.5 m 이하라 점프로 오름)
- **플레이어 픽셀화 제외**(사용자 결정): `PC_Renderer` Opaque·Transparent Layer Mask에서 `Player` 뺌, Render Objects `PlayerSprite`(이벤트 After Post Processing + 1 = 601, Transparent, `Player` 레이어) 추가, `PlayerSilhouette` 이벤트도 601. 도트 필터(`PixelGrid`, 600) 뒤에 그려져 2D에서도 원래 스프라이트 해상도. 3D에서 벽 뒤로 가면 가려지는 것 확인(깊이 검사 유지). 전환 격자가 덮는 동안에도 플레이어는 또렷하게 보인다
- **발견한 문제(이번 변경 전부터)**: 플레이어 실루엣(`PlayerSilhouette` + `Game/SilhouetteCutout`)이 보이지 않는다. 벽 뒤에 완전히 숨겨도, 이벤트를 원래(After Opaques)로 돌려도, 깊이 검사를 Always로 바꿔도 아무것도 그려지지 않음. pixel 브랜치 기록에도 동작 확인은 없음. 설정은 Greater·601로 되돌려 둠. 원인 조사는 사용자 결정 대기
- **Owlet 점프·낙하 애니메이션 수정**(2026-11-25, 사용자가 추가한 클립이 부자연스러움): `Owlet.controller` Any State 전환을 MCP로 고침
  - Fall 조건 `Speed Less -0.1`(수평 속도라 절대 참이 안 됨) → `VelocityY Less -0.1`
  - Jump 조건 `VelocityY Less 0.1`(꼭대기·낙하 중에도 참) → `VelocityY Greater 0.1`
  - 모든 전환 `Can Transition To Self` 끔(켜져 있으면 조건이 참인 동안 매 프레임 첫 프레임부터 다시 시작해 멈춰 보임. Idle·Run도 같은 문제), 전환 시간 0.25 → 0(스프라이트는 섞이지 않아 지연만 생김)
  - 확인: 위로 10 m/s를 주면 Jump → 꼭대기에서 Fall → 착지 Idle 순서
- 남은 생각: L2에는 제단이 없어 "뒤쪽 깊이였다"는 걸 3D로 확인할 수 없다. 필요하면 다리 앞뒤에 제단 2개를 두는 안

## C단계 다듬기 (2026-11-27)

### 결정
- 제단·포탈 겉모습 확정(포탈은 이펙트 추가), 배경 색은 추후, 이동 오브젝트 화살표는 추후 퍼즐 안내용으로

### 플레이어 실루엣 원인과 수정
- 원인: `PlayerSilhouette`가 Override Mode = **Shader**(`Game/SilhouetteCutout`)였다. Shader 모드는 원래 머티리얼 값을 쓰는데, 플레이어가 SpriteRenderer(`Sprite-Unlit-Default`)로 바뀌면서 그 머티리얼에 `_Cutoff`·`_SilhouetteColor`가 없어 아무것도 그려지지 않았다
- 확인(MCP, 플레이 중 카메라 렌더): 플레이어를 Z +4 발판 뒤로 반쯤 숨김 → Shader 모드는 없음, Material 모드 + URP Unlit은 사각형(통로는 정상), Material 모드 + `SilhouetteCutout`은 스프라이트 모양 흰색 실루엣
- 수정: `M_Silhouette` 셰이더 URP Unlit → `Game/SilhouetteCutout`(흰색, Cutoff 0.5), `PC_Renderer` `PlayerSilhouette` Override Mode → Material(`M_Silhouette`). `_MainTex`·flipX는 SpriteRenderer가 렌더러 값으로 넘겨 Material 모드에서도 잘린다. 깊이 Greater·이벤트 601은 그대로
- `Stencil Ref 1 NotEqual`은 pixel 브랜치의 WorldLit 판(스텐실 1)용이라 지금은 효과 없음(스프라이트는 스텐실을 쓰지 않음). 그대로 둠

### 포탈 이펙트
- `Prefabs/Level/ExitPortal`에 자식 `Sparkles`(ParticleSystem, 로컬 y −1 = 트리거 바닥, 위로 방출): 상자 1.2 × 1.6(Z) 바닥에서 초당 28개, 수명 1.5~2.2초, 속도 0.7~1.1 m/s, 크기 0.18~0.28 m(2D 도트 2칸 이상), 흰색~연노랑, 나타났다 사라지는 알파, 끝으로 갈수록 작아짐, 월드 공간, prewarm, 그림자 없음
- 머티리얼 `Materials/Kenney/M_FX_PortalSparkle`(URP Particles/Unlit, 투명 가산, 텍스처 없음 = 네모 도트)
- L3 포탈(프리팹 인스턴스)에 자동 반영

### 잔디 테두리 늘리기
- Kenney `block-grass-large`의 잔디 띠는 위쪽 0.25 m(= `rimHeight`, 정점 줄 0.75·0.875·1.0)라, 그 정점들의 윗면까지 거리에 배율을 곱한다
- `TerrainChunkTiles.rimStretch` 추가(기본 1, 에셋 값 **2** → 잔디 0.5 m). 덩어리 높이의 절반을 넘지 않게 자른다(높이 1 덩어리 = 0.5 m)
- `TerrainChunk.SlicedMesh`가 같은 크기 메시 에셋이 있으면 정점만 다시 써서 GUID·참조를 유지(전에는 있으면 그대로 반환). 그래서 값을 바꾼 뒤 덩어리마다 `다시 채우기`를 하면 반영된다
- 이번에는 `Art/Generated/` 메시 18개를 MCP로 모두 다시 만듦(씬·프리팹 모두 반영). 콜라이더는 바뀌지 않음(겉모습만, 외곽 = 콜라이더 유지)

## 데모 R1~R7 아트 적용 (2026-11-27, 사용자 요청으로 MCP)
구조 확인용. 퍼즐 배치(위치·크기·스위치 대응표)는 B단계 그대로, 겉모습만 바꿈

- `Demo` 활성. 그레이박스 오브젝트는 지우고 프리팹 인스턴스로 교체(이전 상태는 커밋 `1f49551a`)
  - 고정 발판·벽(World 큐브) → `TerrainChunk`: X = 왼쪽 끝, Y = 윗면, Z 그대로. 아래 끝이 경계 아래(−2)면 `Fill To Room Bottom`, 아니면 높이 그대로(R2 `C_Illusion` 8×1, R6 `W` 1×4). 장식 Seed는 1부터 차례로
  - 폭이 1 m 단위가 아닌 것은 R1 `E`(9.5 m)뿐 → 10 m로 오른쪽만 늘림(경계·출구 너머라 플레이 영향 없음)
  - 이동 발판 → `Mover`(피벗이 가운데 → 윗면 왼쪽 끝으로 바뀌어 `positionB`도 같은 만큼 옮김), 시간·밀어냄·마스크 값 복사
    | 이름 | 크기 | 피벗 A | positionB |
    | :--- | :--- | :--- | :--- |
    | Door_R5 | 1×6 | (2816.5, 4, 0) | (2816.5, 10, 0) |
    | Lift_R6 | 10×1 | (3020, −10, −4) | (3020, 0, −4) |
    | ZMover_R7 | 6×2 | (3216, 0, −4) | (3216, 0, 4) |
    | Blocker_R7 | 1×6 | (3229, 4, 0) | (3229, −10, 0) |
  - 제단 → `Altar`, 스위치 → `Switch`(대상 다시 연결: R5→Door_R5, R6→Lift_R6, R7a→ZMover_R7, R7b→Blocker_R7), 사다리 → `Ladder_4`(R2·R4, 트리거 1.2×5×2·`ClimbTop` 2.4 같음), R7 포탈 → `ExitPortal`
  - 배경판 Z 15 → 25, 배경 나무를 L 룸과 같은 무늬(룸 왼쪽 끝 +3·+9·+16·+22, Z 16~19)로 24 m마다
- 흐름: L3 끝 `ExitPortal` → `RoomExit`(4429.3, 2, 0 → R1, 방향 +1). R1~R7 순서 4~10, `RunStats.rooms` = [L1, L2, L3, R1 … R7]. 시작은 그대로 L1
- 확인(MCP): 룸별 2D 정면·3D 캡처로 배치 확인, 저장된 씬에 `positionB`·연결 값 남음, 콘솔 오류 없음. 플레이 확인은 사용자
- 남는 문제: R1→R2(1.5 → 0)·R2→R3(4 → 0)·R4→R5(4 → 0) 출구·입구 바닥 높이 차는 그대로. L3 → R1은 둘 다 0

## D단계 A: 압력판 (2026-12-01)
- `PuzzleSwitch`에 `mode`(Toggle / PressurePlate), `trigger`, `blockMask`(World), `pressDepth` 추가. 밀 수 있는 블록을 트리거 범위로 직접 조회(토글은 올라온 순간 한 번, 압력판은 위에 있는 동안). 센서는 `PlayerEntered(counts)`/`PlayerLeft()`로 알림(공중에서는 갱신 안 함, 리셋·전환 직후 겹침은 토글 누름 아님)
- `TriggeredMover.MoveTo(toB)`: 이동·대기 중에도 그 자리에서 목표만 바꿈, 시간은 남은 거리 비율. `Toggle()`은 이동 중 무시 그대로
- MCP: `Switch` 프리팹에 `trigger`·`blockMask` 연결(Greybox 비활성 스위치 6개는 프리팹이 아니라 비어 있음, 켜면 Awake 오류), `Prefabs/Level/PressurePlate`(트리거 2.2×0.3×2.2, `button-square` 넓게, 받침 콜라이더 없음), `M_K_Plate_A/B`(연두)

## 허브 초안 v3: 광장 (2026-12-01, 사용자 요청으로 MCP 배치, 검토 대기)
v1(한 줄)·v2(3층 지그재그)는 "평평한 땅에서 가로·세로(X·Z)로 넓게" 피드백으로 지움. 튜토리얼 끝에서 제단을 보여 주고, 허브 도착 직후 제단으로 3D로 바꿔 돌아다니는 흐름(사용자 결정). `Ladder_7`은 지움

- `TerrainChunk`에 `depth`(Z 두께, 0 = 기본 2 m) 추가. 광장 바닥 `Plaza`는 64 × 깊이 26(X 5000~5064, Z −13~13) 덩어리 하나
- `Room_Hub` 카메라 경계 X 4999~5065 · Y −2~10(2D 때만 씀). B단계 전이라 입구·리스폰 지점·잠금 문은 표시용
- 도착(체크포인트 X 5001.5, Z 0, 2D) → `Altar_Start`(X 5004) → 2D로는 `Wall_Start`(X 5008, Z −8, 높이 3)에 막힘 → 3D로 돌아감
- 입구는 광장 가장자리에서 깊이 방향으로 6 m 튀어나온 폭 2 m 부두(`Pier_n`) 끝(`Entrance_n` + 깃발). 부두 시작에 잠금 문(`LockDoor_n`). 입구마다 리스폰 지점 + 제단(`Altar_Respawn_n`)
- 2D 구간: 도착 X 5000~5012, ① 5012~5026, ② 5026~5044, ③ 5044~5064. 리스폰 지점과 다른 입구는 X가 겹치지 않음

| 입구 | 위치 | 퍼즐 | 리스폰 지점 |
| :--- | :--- | :--- | :--- |
| ① | 북쪽 부두 X 5018~5020, Z 13~19 | 없음(시작 제단 → 3D가 곧 ① 퍼즐) | (5023, 1, 8) |
| ② | 남쪽 부두 X 5034~5036, Z −13~−19 | 높이 1 단(`SwitchPad_2`, X 5028~5031, Z −4) 위 `Switch_2` → 부두 위 `Door_2`(Z −16)가 위로 열림 | (5040, 1, −8) |
| ③ | 북쪽 부두 X 5058~5060, Z 13~19 | `Block_3`(X 5049, Z 4)을 +X로 5칸 밀어 `Plate_3`(X 5054)에 올림 → 부두 위 `Door_3`(Z 16)가 위로 열림 | (5062, 1, 8) |

## 룸 추가 절차 (사람이 에디터에서, 프리팹으로)
0. **처음 한 번: 그리드 스냅 설정** (Unity 6은 메뉴가 아니라 씬 뷰 상단 툴바). 격자 아이콘 옆 ▼에서 Grid Plane Z·Size 1, 격자+자석 아이콘(Grid Snapping) 켜기, 자석 옆 ▼에서 Move 1. 핸들 방향은 Global. 툴바가 안 보이면 씬 뷰에서 `` ` `` 키 → Grid and Snap 체크. (2026-11-24 설정 완료 확인) Z는 4의 배수만 쓰므로 Z는 인스펙터 Position Z에 직접 입력한다(-4, 0, 4)
1. `Prefabs/Level/Room`을 `Levels` 아래로 끌어다 놓고 이름을 `Room_Ln`으로 바꾼다. 다른 룸과 200 m 이상 떨어진 X(예: L1 4000, L2 4200 …), Y 0, Z 0에 둔다
2. `Room` 값: 순서(앞 룸 + 1), 낙하 높이(가장 낮은 바닥 아래쪽보다 충분히 아래, 기본 −6), **카메라 경계는 월드 좌표라 룸을 옮겨도 따라오지 않는다**: 중심 X = 룸 X + 경계 폭/2, 세로 Y −2 ~ 10이면 중심 Y 4·크기 Y 12, 가로 약 21 m 이상
3. 체크포인트(Room 프리팹 안)는 카메라 경계 왼쪽 끝 + 1.5 m, 입구 바닥 윗면 + 1에 둔다. 경계 왼쪽 끝 ~ 체크포인트는 충돌 오브젝트 없이 비운다
4. 지형: `TerrainChunk`·`Chunk_*`를 룸 자식으로 놓는다. 위치 X = 왼쪽 끝, Y = 윗면 높이, Z = 0 / ±4 / ±8. 폭·높이는 인스펙터에서 바꾼다. 바닥 덩어리는 `Fill To Room Bottom`을 켠다. 덩어리끼리 `Seed`를 다르게 주면 윗면 장식 배치가 달라진다
   - **콜라이더 이음새**: 같은 Z에서 윗면 높이가 같은 덩어리를 나란히 놓으면 콜라이더 이음새에 플레이어(특히 2D 몸의 가운데 상자)가 걸릴 수 있다.
     1. 먼저: 나란히 놓지 말고 덩어리 **하나의 `Width`를 늘린다**(콜라이더도 하나라 이음새가 없다). 덩어리를 나누는 곳은 윗면 높이나 Z가 바뀌는 곳만
     2. 아래쪽 높이·장식 때문에 꼭 나눠야 하면: 평평하게 이어진 덩어리들의 루트 `BoxCollider` 체크를 끄고, `Prefabs/Level/FloorCollider`(아직 없음, 승인되면 MCP로 만듦. 빈 오브젝트, `World`, BoxCollider, 피벗 = 윗면 왼쪽 끝, Z 두께 2 m) 하나를 놓아 구간 전체(윗면 ~ 가장 높은 아래 끝)를 덮는다. 끈 콜라이더는 `TerrainChunk`를 다시 채워도 꺼진 채 남는다
     3. `Mover`·`Altar`·`Switch` 등 기믹 프리팹의 콜라이더는 끄지 않는다(움직이거나 판정에 쓰임)
5. 기믹: `Altar`·`Switch`·`PressurePlate`·`Mover`·`Ladder_4`·`PushableBlock`을 놓는다. 다른 높이의 사다리는 프리팹을 복사해 트리거 높이·`ClimbTop`·`Visual/Model` 세로 배율만 바꾼다(모델은 3 m 이하 `ladder`, 그보다 길면 `ladder-long`). `Altar`·`Switch`는 바닥 윗면 높이에 루트를 둔다. 스위치 `movers`에 대상 `Mover`를 넣고, `Mover`의 `positionB`(월드 위치)·시간을 정한다. 사다리 아래 끝은 발판에 닿게, `ClimbTop`은 위 발판 윗면 + 0.9
6. 이전 룸 끝에 `Prefabs/Level/RoomExit`를 놓고 `destination` = 새 룸, 방향 +1. 위치는 이전 룸 카메라 경계 오른쪽 끝 + 1.3 m, 마지막 바닥을 경계 밖 3 m까지 늘린다. 출구 Y의 바닥 높이와 새 룸 입구 바닥 높이를 맞춘다
7. 마지막 룸이 바뀌면 `ExitPortal`을 새 마지막 룸 끝으로 옮기고, 이전 룸에는 `RoomExit`를 둔다
8. `GameRoot`의 `RunStats.rooms`에 순서대로 추가한다(빠뜨리면 시작할 때 경고)
9. 지형 표면 장식(`Prefabs/Decor/Surface/`, Polybrush): 옆면용(`Side_*`)은 지형 윤곽 밖으로 튀어나오지 않게 반쯤 박고(앞·뒷면에만, 좌우 끝 면은 2D 윤곽이 바뀌므로 금지), 윗면용(`Top_*`)은 0.3 m 이하만, 디딤판처럼 보이는 모양 금지, 제단·스위치·압력판·사다리·입구 주변은 비운다(명세 2.3)
10. 배경: `Deco/Deco_*`를 Z 14 이상(그 룸의 가장 뒤 오브젝트 Z + 10 이상)에, 배경판을 Z 25 근처에 둔다. 콜라이더 없는 장식만
11. 씬을 저장하고 "Ln 점검해 줘"라고 요청한다

## "Rn 점검해 줘" — MCP로 확인할 항목
에이전트는 아래를 읽기만 하고(고치지 않음), 항목별 통과/문제와 오브젝트 이름·값을 표로 보고한다. 고칠지는 사람이 정한다.

| # | 항목 | 확인 방법 · 기준 |
| :--- | :--- | :--- |
| 1 | Z 배치 | 룸 안 모든 World·Interaction 오브젝트(체크포인트·룸 출구 제외) 위치 Z가 4의 배수. 배치 범위 기본 −4 ~ +4, 최대 −8 ~ +8 |
| 2 | 두께 | World `BoxCollider`의 월드 Z 크기가 2 m(제단 `Body` 2, 스위치 받침 1.8, 사다리 판은 콜라이더 없음). `Kenney/Solid` 소품은 예외로 따로 표시(모델 두께). 루트 스케일이 균일하지 않은 모델이 없는지(찌그러짐) |
| 3 | 겉모습 = 콜라이더 | `TerrainChunk`의 `Body` 크기·위치 = `BoxCollider` 크기·중심(다시 안 채워진 덩어리 없음), 모델 자식에 콜라이더가 없는지, 기믹 모델 범위가 콜라이더와 ±0.05 m 안에서 맞는지 |
| 4 | 점프 기준 | 같은 2D 경로(X·Y)에서 건너는 틈 ≤ 3 m, 오르는 단차 ≤ 1.5 m. 막을 곳은 틈 ≥ 5 m 또는 높이 ≥ 2.5 m. 3D 지름길: 깊이가 다른 발판 사이 Z 틈(4 m 간격 → 실제 2 m)과 X 틈을 대각선으로 계산해 의도하지 않게 닿는 곳 |
| 5 | 안전 구역 | 체크포인트 중심 X ±1.5 m, 윗면부터 높이 2.5 m(Z 전체)에 `Mover` 경로(A ~ B)·`PushableBlock` 이동 범위가 들어오지 않음 |
| 6 | 입구 비움 | 카메라 경계 왼쪽 끝 ~ 체크포인트 X 사이에 World 콜라이더가 없음(바닥 윗면 아래는 허용) |
| 7 | 출구 앞 비움·위치 | `RoomExit` X = 경계 오른쪽 끝 + 1.3 m(±0.2), 마지막 바닥이 경계 밖 3 m까지, 출구 높이 구간(1×3)에 막는 벽 없음. 출구 바닥 윗면 = 다음 룸 입구 바닥 윗면 |
| 8 | 룸 등록·순서 | `RunStats.rooms`에 들어 있고, 목록 순서 = `Room.order` 오름차순 = 출구로 이어지는 순서. 체크포인트 연결, 낙하 높이 < 가장 낮은 바닥 아래쪽 |
| 9 | 출구 연결 | 이전 룸 `RoomExit.destination` = 이 룸, 이 룸 `RoomExit.destination` = 다음 룸(마지막 룸이면 `ExitPortal`만), 방향 +1 |
| 10 | 2D 실루엣 | 2D 시작 상태 스크린샷(정면)과 X·Y 겹침 계산으로: 의도하지 않은 착시 다리·막힌 길, 2D에서 밟히는 스위치, 너무 일찍 닿는 포탈, 앞 깊이에 가려지는 제단·스위치·포탈, 제단과 사다리·스위치의 2D 겹침, 사다리와 겹치는 충돌 오브젝트, 덩어리처럼 보이는 배경 장식(돌·바위) |
| 11 | 기타 규칙 | 3D 구간에 출구 제단 1개 이상, 제단·블록이 `Mover` 위에 없음, 승강 경로 위 비움, 장식(`Deco/`, `Kenney/*/Deco/`)에 콜라이더 없음·Z가 가장 뒤 오브젝트 + 10 이상, 레이어(World/Interaction) |
| 12 | 저장 | 씬이 저장됐는지, 콘솔에 미등록 룸·참조 누락 경고가 없는지 |

## 남은 일 (2026-11-27 정리)

### 사람이 할 작업
1. 미사용 머티리얼 삭제: `Materials/Kenney/M_K_Mover_Grass.mat`·`M_K_Mover_Rock.mat`·`M_K_Chunk.mat`·`M_K_Chunk_Mover.mat`
2. 다른 PC에서는 `Assets/ThirdParty/TinyMonsters/`를 같은 경로에 받아 둔다(없으면 Owlet Missing)
3. 튜토리얼 L1~L3 플레이 확인(점프 거리·난이도, L3 3D 우회 → 출구 제단)

### C단계 작업
| 항목 | 상태 | 할 일 |
| :--- | :--- | :--- |
| 데모 전체 아트 | L1~L3만 | L4~ 배치(위 "룸 추가 절차"), 룸마다 "Ln 점검". R4~R7 퍼즐(3D 우회, 스위치 문, 승강 착시, Z 이동)을 L 시리즈로 옮기면 데모 7룸 |
| 배경 색 | 원래 색 | **추후 결정**(명세 6장으로 옮김) |
| 플레이어 실루엣 | 수정함(2026-11-27) | 사용자 플레이로 3D 벽 뒤·2D 사다리 뒤 확인 |
| `FacingMarker` | 비활성 | 배치 확정 뒤 삭제 |
| 제단·포탈 겉모습 | **확정**(2026-11-27) | 포탈에 빛 조각 파티클 추가 |
| 잔디 테두리 | 2배(0.5 m)로 늘림 | 플레이로 느낌 확인, 필요하면 `rimStretch` 조정 |
| 높은 덩어리 옆면 | 미확인 | 그라데이션이 길게 늘어나는 것이 괜찮은지 |
| 퍼즐 안내 화살표 | 없음 | **추후** 퍼즐에 맞춰 안내용으로 추가(명세 6장) |

### 명세 정리 (C-4)
- 6장 "색 규칙 세부"(스위치·포탈 색) 제안·확정 후 3.6에 반영, "얇은 요소 두께 규칙"(사다리 판 0.1 m 등) 3.6으로 옮김
- 5장 로드맵 12주차 상태 갱신("A 구현" → B·C 진행 상황)

### 결정 대기
1. 스위치 색(명세 6장 "색 규칙 세부"에 남은 부분)
2. L2 착시 다리 앞뒤 제단 2개 추가 여부(3D로 깊이 확인)
3. R 시리즈 유지 여부(2026-11-27 아트 적용·L3 뒤에 연결해 켜 둠). 유지하면 R1~R7 플레이 확인, R2 얇은 판자 단서, R3 3D 막음 구성, 출구·입구 바닥 높이 차(R1→R2, R2→R3, R4→R5)가 남음
4. Stage 4(R8~R9) 계속 보류 여부
5. `DimensionTransitionConfig.asset` 격자 16·격자선 0.3(사용자 조정) ↔ 명세 30 px·0.35: 명세를 고칠지 값을 되돌릴지

### 알려진 연출 문제
- 슬라이드 시작 때 경계 밖 빈 배경이 잠깐 보임, 3D에서 넘어오면 원근 → 직교가 가림 없이 바뀜
