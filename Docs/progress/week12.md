# 12주차 진행 상황 (2026-11-13 작성)

기준 문서: `Docs/prompts/week12.md`, `Docs/spec.md` 2.2·2.3·3.1·3.4·3.6·3.7·4·6, `Docs/art-plan.md`

## 상태 요약
| 단계 | 내용 | 상태 |
| :--- | :--- | :--- |
| A | 공통 월드 셰이더·조명 전환, 룸 출구(순간이동), 2D 룸 카메라 경계, 플레이어 방향 | 완료, 사용자 확인 통과. 커밋 `1d08ed15` |
| B | 데모 레벨 R1~R7(+R8~R9) | Stage 1(R1~R3) 커밋 `86a4d192`, Stage 2(R4~R5) 커밋 `962892a3`, Stage 3(R6~R7) 커밋 `426e653a`. **B단계 Stage 3까지 완료, Stage 4 보류**(출구 포탈은 R7 끝 그대로). R1~R7 사용자 플레이 확인 대기. 룸 이동 연출 다듬기(2026-11-17) 완료 |
| C | 아트(Kenney), 플레이어 모델, 색 규칙·두께 확정 | 대기 |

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

## 룸 추가 절차
1. `Demo` 아래에 빈 오브젝트 `Room_Rn`을 만들고 다른 룸과 200 m 이상 떨어진 X에 둔다. `Room` 컴포넌트를 붙인다
2. `Room` 값: 순서(앞 룸 + 1), 낙하 높이(가장 낮은 바닥 아래쪽보다 충분히 아래), 카메라 경계(세로 12 m 이상, 가로 약 21 m 이상. 경계 Z 크기는 상관없음)
3. `Prefabs/Checkpoint`를 룸 자식으로 놓고(입구 바닥 윗면 + 1, 2D로 설 수 있는 곳) `Room.checkpoint`에 연결한다. 카메라 경계 왼쪽 끝 + 1.5 m에 두면 걸어 들어오는 길이가 1.9 m다. 경계 왼쪽 끝에서 체크포인트까지는 충돌 오브젝트 없이 비운다
4. 발판·벽은 `World` 레이어 큐브(Z 4의 배수, Z 두께 2), 제단·사다리·포탈은 데모 룸에 있는 것을 복사한다(제단은 받침형 `Body`, 그레이박스 제단은 Z 파이팅이 있음). 스위치·문은 데모 룸(R5)에서 복사하고(스위치는 받침형 `Visual`) `movers`·`positionB`를 새로 설정한다
5. 이전 룸 끝의 `RoomExit`(Interaction 레이어 트리거, 1×3×2) `destination`을 새 룸으로, 방향 +1. 출구는 카메라 경계 오른쪽 끝 + 1.3 m(2D 화면 밖)에 두고, 마지막 바닥을 경계 밖 3 m까지 늘린다
6. 마지막 룸이 바뀌면 출구 포탈을 새 마지막 룸 끝으로 옮기고, 이전 룸에는 `RoomExit`를 둔다
7. `GameRoot`의 `RunStats.rooms`에 순서대로 추가한다(빠뜨리면 시작할 때 경고)
8. 배경판을 복사해 룸 중앙 Z 15에 둔다
9. 2D 정면 실루엣과 3D 지름길을 확인하고 씬을 저장한다

## 남은 일
- A단계 사용자 플레이 확인 (완료, 커밋 `1d08ed15`)
- B단계: R1~R7 플레이 확인. Stage 4 보류. 배치를 손볼 때 출구·입구 바닥 높이 맞추기
- C단계: 아트, `FacingMarker` 삭제

## 아트 비교 시험: 픽셀 타일셋 (브랜치 `art-test/pixel`)
- 범위: R2·R3 겉모습만. ThirdParty/Swamp 원본 직접 참조(시험용). 스크린샷 `Docs/art-test/pixel/`.
- `Game/WorldLit`에 `_WorldTile` 토글(`_WORLD_TILE`) + `_TopEdgeMap` 추가: 월드 좌표 UV(1 m = 타일 1장), 옆면 맨 윗줄 1 m만 윗면 타일, 윗면은 채움 타일. 기존 머티리얼은 토글 꺼짐 = 이전과 같은 코드 경로.
- 머티리얼 `Materials/ArtTest_Pixel/`(발판 Tile_02/Tile_12, 배경·사다리·나무·바위·덤불은 URP Unlit 컷아웃). `CameraPreset_2D.pixelSize` 6 → 3.
- 걸린 문제: 1080p에서 2D 30 도트/m vs 타일 32 px/m라 텍셀이 일부 빠짐, 배경 이미지(16 px/m)가 너무 밝고 커서 발판과 경쟁, 벽·바닥이 같은 채움 타일로 이어져 경계가 안 보임, 3D에서 배경 판 아래가 비고 장식 판이 공중에 뜸. 이음새는 없음.

### 시험 2: Nature 타일 + Owlet 플레이어 (2026-11-17)
- 발판·벽(`M_PX_Ground`): ThirdParty/Nature `tile43.png` 한 장에서 16 px 줄 두 개만 씀. 윗면 띠 = 맨 윗줄(Offset y 2/3), 채움 = 둘째 줄 갈색 흙 + 돌(Offset y 1/3), 둘 다 Tiling (1, 1/3) → 48×16 px = 3 m × 1 m. 남색 바탕 줄은 안 씀. Point, 압축 없음, 밉맵 끔.
- `Game/WorldLit`: 월드 타일일 때 Tiling·Offset = 텍스처에서 잘라 쓸 영역, `_PixelsPerMeter`(16)로 반복 크기 결정. `_TopEdgeMap`에 Tiling·Offset 추가. 알파 잘라내기 토글 `_AlphaClip`(`_ALPHATEST_ON`)·`_Cutoff`를 모든 패스(그림자·깊이·노멀 포함)에 추가.
- `CameraPreset_2D.pixelSize` 3 → 6 → 1(사용자 요청: 2D 픽셀화 끔, 시험용).
- 플레이어: `Player.prefab` `Visual/Sprite`(Quad, 콜라이더 없음, `Player` 레이어, 그림자 양면) + 머티리얼 `M_PX_Owlet`(WorldLit 알파 잘라내기, `Owlet_Monster.png`를 그림 영역 21×26 px로 잘라 키 1.6 m·발 = 캡슐 바닥). `Visual` 캡슐 MeshRenderer와 `FacingMarker`는 끔.
- 새 스크립트 `Player/PlayerSpriteBillboard`: 판을 카메라 Yaw 쪽으로 세우고 `Visual.forward`가 화면 왼쪽이면 X 스케일을 뒤집음. `viewCamera`는 씬 인스턴스 오버라이드.
- 실루엣: `PC_Renderer` PlayerSilhouette Render Objects를 Override Mode Material → Shader(`Game/SilhouetteCutout`)로 바꿈. 원래 머티리얼의 `_BaseMap`·`_AlphaClip`·`_Cutoff`를 받아 판의 투명 부분을 자르고 흰색으로 그린다. `M_Silhouette.mat`은 이제 안 씀.
- 수정(사용자 요청): 판이 카메라를 향하던 방식 → 종이 인형 방식. `Visual/Sprite`는 빈 부모(Y −90°, 그림의 앞 = `Visual` 바라보는 방향)이고, 자식 Quad 7장(`Layer0~6`)을 Z 0.12 m에 걸쳐 겹쳐 두께를 냄. `PlayerFacing`이 `Visual`을 돌리는 대로 3D에서 이동 방향을 따라 돈다. 2D에서는 `Visual`이 ±X라 정면으로 보이고, 왼쪽이면 뒷면(좌우 뒤집힌 그림)이 보인다. 사다리에서만 카메라 쪽으로 세움(`PlayerSpriteBillboard`). `WorldLit`에 `_Cull`(양면) 추가, 뒷면은 노멀을 뒤집어 음영. `M_PX_Owlet._Cull` = Off.
- 수정(사용자 피드백 "뒤에서 안 보임"): `_Cull` 양면 방식을 빼고, 홀수 판(`Layer1·3·5`)을 Y 180° + X 스케일 −1로 뒤집어 뒷면 그림(좌우 반전)을 따로 그림. `WorldLit`의 `_Cull`·뒷면 노멀 코드는 삭제.
- 수정: 겹친 판끼리 서로 가려 실루엣이 몸 전체를 하얗게 덮던 문제. `WorldLit` ForwardLit에 스텐실 쓰기(`_StencilRef`, 기본 0) 추가, `M_PX_Owlet._StencilRef` = 1, `SilhouetteCutout`은 스텐실 1인 곳(플레이어가 보이는 곳)을 건너뜀.

### 시험 3: Owlet 애니메이션 준비 (코드만, 2026-11-17)
- `PlayerSpriteBillboard`: `Visual/Sprite`(SpriteRenderer + Animator) 대상. 카메라 Yaw로 세우고 `SpriteRenderer.flipX`로 좌우.
- 새 `PlayerAnimatorParams`: Speed(수평 속도, 룸 이동 걷기 중 = `MoveSpeed`, 다른 연출 중 = 0), Grounded(걷는 중엔 true), VelocityY, Climbing. 읽기만 함.
- `SilhouetteCutout`: 스프라이트 `_MainTex` 알파로 자르고 `unity_SpriteProps` flip 적용, Cull Off.
- 에디터 작업 안내: `Docs/art-test/animation-guide.md` (시트 표, 가져오기, 오브젝트, 클립, Animator, Render Objects Queue Transparent). 씬·프리팹·에셋은 건드리지 않음.

### 시험 4: Owlet 애니메이션 적용 (2026-11-24)
- 사람이 안내대로 적용: 클립 5개·`Art/Owlet/Owlet.controller`, `Visual/Sprite` SpriteRenderer + Animator.
- `PlayerAnimatorParams`: 사다리에 매달려 멈추면 `Owlet_Climb` 첫 프레임(등)에 고정(`animator.speed` 0).
- 남은 문제: `Owlet.controller` 전환이 Transition Duration 0.25·Can Transition To Self 켬이라 상태가 늦게 바뀜, Jump/Fall 조건이 `Speed`로 들어가 Fall이 안 나옴. 가이드 2-4대로 고친다. 자세한 기록은 `Docs/art-test/pixel-art-test-log.md`.
