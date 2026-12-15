# 13주차 진행 기록: 레벨 재설계

설계: `Docs/level-redesign.md`, 좌표 도면 `Docs/level-redesign-draft.html`. 명세 반영은 커밋 `6140f299`.

## 지금 상태 (2026-12-15)

아래 날짜별 기록의 요약이다. 기록 속 "남은 일"과 다르면 이 절이 맞다.

| 영역 | 된 것 |
| :--- | :--- |
| 레벨 | 튜토리얼 2룸, 허브, S1 3룸, S2 4룸, S3 5룸. 룸 왕복, 룸 사이 문양 문, 허브 입구 잠금(자물쇠) |
| 흐름 | 진행 저장, 스테이지별 결과("N초 후 광장으로") → 허브 중앙, 최종 결과, 일시정지 [광장으로], 튜토리얼 키 안내, 타이틀 Owlet's View [이어하기]·[새로 하기](확인 창)·[튜토리얼]·[종료하기], 스테이지 입장 연출(멈춤·빛·벨 → 어둡게 → 바로 서기 → "Stage N") |
| 기믹 | 점프대, 압력판, 유령 발판(차원 연동 발판을 대체), 블록 X·Z 1 m 밀기 |
| 화면 | 배경·아래 숲, 절벽, 3D 빛, 2D 팔레트 24색, 카메라 도트 스냅, 가림 투명화, 타이틀 배경 장면(5초마다 2D↔3D, 카메라 천천히 이동) |
| UI | 어두운 칸 + 흰 테두리, Neo둥근모, 머리 위 말풍선(글자 키), 일시정지 어둡게 |
| 손맛·소리 | 점프·착지 늘임/누름, 점프·착지·걷기 먼지, 스위치 눌림·색, 풀·꽃 바람. 효과음 전부(전환·블록·막힘·스위치·점프·착지·룸 이동·클리어·이동 오브젝트·UI·입구), 배경음악 타이틀/게임 2곡 |

**남은 일**

1. 튜토리얼부터 S3까지 **직접 플레이로 깨 보기**(특히 허브 ②·③ 퍼즐, S2-2 사다리, S3 블록 칸 수). 배치는 코드로만 확인했다.
2. 소리 크기 균형을 귀로 확인(효과음·배경음악 0.35).
3. 빌드해서 확인: 진행 저장 유지, [종료하기], 해상도별 UI. Product Name을 바꾸면 저장(`PlayerPrefs`)이 새로 시작되니 빌드 전에 정한다.
4. 14주차: 디버그 키 삭제(`DebugKeys` TODO), 프로파일러로 실제 빌드 프레임 확인.
5. (12-15 결정) 허브④·S4는 만들지 않고 S2·S3 룸을 늘림. 미배정 연출 4개(명세 6장)는 필요하지 않다고 판단해 제외.

## 완료 (2026-12-09)

- 명세·CLAUDE.md 8절에 재설계 반영(종합 룸, 룸 양방향·룸 사이 영향, Z ±16/±24, 2D 몸 100 m, 카메라 60 m, 마당, 점프대·차원 연동 오브젝트).
- 코드: `RoomExit` 도착 체크포인트, `RunStats` 현재 체크포인트, `JumpPad`, `DimensionLinkedMover`, `TriggeredMover.SnapToA`.
- `TerrainChunk`(에디터 도구): 편집 모드 `Update`에서 항상 크기 변화를 확인해 다시 채운다. MCP로 값을 넣으면 `OnValidate`가 불리지 않아 겉모습·콜라이더가 안 바뀌던 문제.
- 기존 맵 삭제(사용자 결정): `Levels/Room_L1~L3`, `Levels/Hub`(v3), `Demo`, `Greybox`, `TestRooms`. 커밋 `8f366c76`에 남아 있다.
- 허브 그레이박스 `Levels/Hub` (MCP, 장식 없음).

## 에디터 작업 (MCP)

| 대상 | 내용 |
| :--- | :--- |
| `Prefabs/Player.prefab` | Body2D 캡슐 2개 높이 40 → 100, 상자 Z 40 → 100 |
| `Settings/CameraPreset_2D.asset` | distance 40 → 60 |
| `Prefabs/Checkpoint.prefab` | 트리거 Z 40 → 100 (허브 ±24를 덮게) |
| `Levels/Hub` | Room(순서 0, 낙하 −10, 카메라 경계 X 0~56·Y −3~11), 체크포인트 (1.5, 1, 0) |
| 허브 지형 | G_Arrival, G_Plaza(30×16), G_PlazaNorth, G_BlockYard, H_Step, 부두 ①(G_PierNorth/End), 부두 ③(G_PierSouth/End), H_Terrace(높이 3), W_Start(시작 벽) |
| 허브 기믹 | Switch_Stair → M_Stair(41, −3, −8 → B 높이 1.5), Block(33, −8) → Plate(35, −12) → M_DoorSouth(문, 0.5초), 제단 5개 |
| GameRoot `RunStats` | rooms = [Hub] |
| Player | 시작 위치 (1.5, 1, 0) |

## 수정 (2026-12-09)

- 발밑 그림자 깜빡임: `FootShadow` 데칼 상자를 발끝이 아니라 레이 시작점(발끝 위 0.5 m)부터 그린다. 걷다가 발이 바닥에 살짝 묻히면 표면이 상자 밖으로 나가 그림자가 사라지던 것(추정 원인, 플레이 확인 대기).
- 조작 안내 문구를 플레이어 머리 위로: `AltarHintText`가 `LateUpdate`에서 플레이어 위치 + `headOffset`(1.6 m)을 화면 좌표로 바꿔 둔다. `viewCamera` = Main Camera (MCP 연결).
- 블록 Z 이동 4 m → 1 m, Z 이동 시간 0.5 → 0.25초 (사용자 요청, X와 같게). 코드 기본값과 `PushableBlock` 프리팹 2개. 명세 2.1-6, 3장 HUD, CLAUDE.md 8절 반영.
- 프레임 드랍 측정: 게임 코드가 아니라 에디터 그리기(씬 뷰·게임 뷰 동시 렌더)가 대부분. 씬 뷰를 닫고 플레이하면 줄어든다.

## S1 배치 (2026-12-09, MCP)

좌표는 `Docs/level-redesign-draft.html`의 S1 데이터 `L(종류, x0, x1, z0, z1, y0, y1)`를 룸 기준 로컬 좌표로 옮겼다.
옮기는 법: `TerrainChunk` 위치 = (x0, y1, (z0+z1)/2), width = x1−x0, height = y1−y0(정수로 반올림, 윗면 y1은 유지), depth = z1−z0. 제단 위치 = (x 가운데, 윗면 y, z 가운데). 출구 = 도면 `door` 칸 가운데.

| 룸 | 부모 위치 | 카메라 경계(월드) | 내용 |
| :--- | :--- | :--- | :--- |
| `Levels/Stage1/S1_1` (order 1) | (200, 0, 0) | 중심 (214, 4) 크기 28 × 14 | 시작 바닥, 벽(X 8, 높이 5), 뒤쪽 마당(Z 3~11), 앞쪽 길(Z −4), 제단 2, `Exit` → S1_2 |
| `Levels/Stage1/S1_2` (order 2) | (300, 0, 0) | 중심 (318, 4) 크기 36 × 14 | 앞 벽(Z −4), 마당, 점프대(높이 4.5), 높은 길(Z 12, 높이 4), 끝 발판(높이 5.5), 제단 3, `Exit` → S1_3 |
| `Levels/Stage1/S1_3` (order 3) | (400, 0, 0) | 중심 (425, 5) 크기 50 × 16 | 벽 1·2·3, 마당, 앞 길, 섬(Z −8)의 점프대(높이 5.5), 높은 길·뒤 줄, 끝(Z −8), 제단 5, `ExitPortal` |
| `Levels/Hub/Exit_S1` | (21.5, 1.5, 20) | | 허브 부두 ① 끝 → S1_1 |

- 새 프리팹 `Prefabs/Level/JumpPad.prefab`: 루트 = Interaction 트리거(2 × 0.6 × 2) + `JumpPad`, 자식 `Body` = World 판(2 × 0.2 × 2), 재질 `Materials/JumpPad.mat`(연두).
- `RunStats.rooms` = [Hub, S1_1, S1_2, S1_3].
- 확인한 것: 저장된 씬 파일에 연결 남음, 지형 콜라이더 크기 = 설정값(19개), 플레이 시작 시 에러 없음.
- **아직 아무도 S1을 플레이로 깨 보지 않았다.** 점프 거리·점프대 높이·착시 동선은 플레이로 확인해야 한다.
- MCP로 `TerrainChunk` 값을 넣은 뒤 겉모습·콜라이더가 안 바뀌면: 에디터 창을 한 번 클릭해 갱신하거나 `Rebuild`를 호출한다. 새 크기마다 `Art/Generated/Chunk_*.asset`이 생기므로 함께 커밋한다.

## 게임 흐름·타이머·허브 수정 (2026-12-10)

사용자 메모(`Docs/todo-game-flow.md` A·B·C·D) 반영. 정한 것: 최종 = S3 → 허브, 스테이지별 **최고 기록**을 `PlayerPrefs`에 저장, 클리어 후 결과 2초 → 허브 자동, 허브 리스폰은 튜토리얼 직후만 도착 지점·그 뒤 광장 중앙.

- 코드
  - `Room.section` (0 허브, 1 튜토리얼, 2 S1, 3 S2, 4 S3, 5 S4 = 진행 저장 번호).
  - `RunStats`: 진행·최고 기록 `PlayerPrefs`(`ClearedStages`, `BestTime{section}`), `StartCheckpoint`(0 → 시작 룸, 1 → 허브 도착, 2+ → 허브 중앙), 타이머는 스테이지 구간에서만, `StartStage`, `ClearSection`.
  - `GameRoot`: [게임 시작]도 전체 초기화(진행에 맞는 위치), 룸 출구로 구간이 바뀌면 튜토리얼 클리어 저장 / 스테이지 진입 시 `ResetScope.Stage`(그 스테이지 퍼즐 전부) + 타이머 0. 포탈 → `Result` 2초(`resultShowTime`) → `ReturnToHub`, 최종 구간이면 `FinalResult`.
  - `PlayerController`: 전체 초기화도 현재 체크포인트로 (GameRoot가 먼저 정함, 리셋 순서 의존 제거).
  - `StatePanelSwitcher.finalResultPanel`, `RunStatsText`에 `BestTime`(구간)·`TotalBestTime`.
  - `DebugKeys` F4 = 진행·기록 초기화(`PlayerPrefs.DeleteAll`).
- MCP
  - 룸 section: Hub 0, S1_1~3 = 2. `Levels/Hub/Checkpoint_Center` + `RunStats.hub`·`hubCenter` 연결. (위치는 아래 "허브 넓히기")
  - S3 쪽 문 `M_DoorSouth`: Z 깊이 2 → 6 (Z −20 ~ −14), `positionB` Z −17 (X는 아래에서 +6). 블록 마당에서 문 옆으로 대각선 점프해 부두에 내리던 우회(문 깊이 2 m < 점프 거리 약 3.7 m)를 막음.
  - `Exit_S1`: 부두 끝 밖(X 21.5) → 부두 위(20, 1.5, 20)로, 포탈 모델·반짝이(`ExitPortal`에서 복사, 콜라이더 없음)를 붙여 보이게. 2D·3D 모두 닿으면 들어감.
  - HUD `TimeText` 끔. `ResultPanel` 버튼 2개 끔. `FinalResultPanel`(총합·S1·S2·S3 최고 기록, [계속] → `ReturnToHub`, [메인으로]) 추가, 스위처 연결. 씬 저장 후 파일 확인.
- 확인: 플레이 모드에서 코드로 입구 → S1(타이머 시작) → 클리어 → 허브 중앙, section 4 가정 → 최종 결과 → 허브, [게임 시작] 위치(진행 1 → 도착, 4 → 중앙). 에러 없음. **2초 자동 이동은 에디터가 뒤에 있어 프레임이 안 돌아 직접 확인 못 함.**
- 남은 일
  - 튜토리얼 맵이 아직 없어 진행 0이면 허브(순서 0)에서 시작한다. 튜토리얼 룸은 section 1, 순서는 허브보다 앞(음수)으로.
  - S2·S3 입구(`Exit_S2`·`Exit_S3`)는 스테이지가 생기면 같은 포탈 모델로. S2·S3 룸 section 3·4.
  - 허브 입구 잠금(A-2), 일시정지 [허브로](A-5), 룸 되돌아가기 출구(E-1).
  - 2D로 광장을 걸으면 X 20에서 S1에 들어간다(의도: 2D 진입 허용). 원치 않으면 입구 X를 광장 밖으로.

### 허브 넓히기 (2026-12-10, 플레이 피드백)

- 문제: 중앙 체크포인트(X 36)가 2D에서 압력판(X 34~36) 위라, 리스폰하자마자 판이 눌려 S3 문이 열리고 블록에 바짝 붙어 섰다. 2D에서는 모든 깊이가 겹쳐 광장 X 20~40에 입구·문·제단·블록·판·스위치가 몰려 있었다.
- 고친 것 (MCP, 사용자 선택 "중앙 단 위 + 제단, 맵을 넓혀서"):
  - 중앙 단 `H_Step`(X 22~28)보다 오른쪽 전부 X +6: G_PlazaNorth, G_BlockYard, 부두③(G_PierSouth/End), M_DoorSouth(B 포함), Block, Plate, Switch_Stair, M_Stair(B 포함), H_Terrace, Altar_Plaza, Altar_Entrance2·3.
  - G_Plaza 폭 30 → 36 (X 10 ~ 46), 허브 카메라 경계 X 0~56 → 0~62 (중심 31).
  - `Checkpoint_Center` → (25, 2, 0) 중앙 단 위, 새 제단 `Altar_Center` (25, 1, 0) — 리스폰 자리에서 바로 E로 3D.
- 2D X 배치 (겹치지 않음): S1 입구 19.5~20.5 | 중앙 단 22~28 (제단 23.9~26.1) | S3 문 30~32 | 입구③ 제단 33.9~36.1 | 블록 38~40 | 스위치 39.25~40.75 | 압력판 39.9~42.1 | 광장 제단 42.9~45.1 | 광장 끝 46 | 계단 47~49 | 테라스 50~62.
- 확인: 리스폰 자리(25, 2)의 2D 몸 겹침 = 체크포인트·제단만. 씬 저장 후 파일 확인. **`Docs/level-redesign-draft.html` 허브 좌표와 달라졌다**(X 22 이상 +6).
- 그대로인 문제: 2D로 X 35(입구③ 제단)에 가면 E로 문 너머 부두③ 끝에 3D로 선다(입구③ 퍼즐 우회).

### 사쿠라이 원칙 재검토 (2026-12-10)

- `Docs/level-redesign.md` 8절에 허브·스테이지 검토표(상·중·하)를 추가하고, 2절 허브를 현재 씬 기준으로 고쳤다. `design-principles.md` 원칙 8·9·14를 이번 결정(중앙 리스폰, 자동 복귀, F4)에 맞췄다.
- 먼저 할 것: 허브 입구③ 제단을 문과 같은 X로, S1-2 미끼 제단 빼기 + 2D 점프대 사전 학습, S1 플레이테스트.

### 원칙에 맞춘 개선 (2026-12-10, MCP·문서)

- 허브: 입구③ 제단 X 35 → (31, 0, −21.5) 문과 같은 X, 문 `M_DoorSouth` 폭 2 → 3 (위치 X 29.5, `positionB` X 29.5). 2D 몸을 문 양옆(X 29.1·32.9)에 두면 문에만 닿고 제단엔 안 닿음 확인. 입구③ 우회 해결.
- S1-2: `Altar_Yard` 로컬 X 10 → 14 (벽 W_Front 오른쪽) — 2D로 걷다 마당 점프대를 밟아 높은 길로 오르는 두 번째 풀이(S1-3 "2D로 섬 점프대"의 사전 학습). `H_End` 윗면 5.5 → 5.0 (단차 1.0), `Exit` Y 6.5.
- 기획: S2-3 턱 보이기, S2-4 섬 스위치 한 방향 통과, S3-3 스위치 단계 빼기 → `level-redesign.md` 3절. 명세 2.3 "입구 너머 제단은 문과 같은 X" 추가, 4장 S1 행.
- **플레이 확인 필요**: S1-2 2D 점프대 경로(점프대 X 15~17에서 튀어 오를 때 높은 길 `H_High`(X 16~, 바닥 Y 2) 옆면에 닿았다가 넘어가는지), 허브 입구③ 3D로 문 연 뒤 제단 사용.

### 명세 현행화 (2026-12-10)

`spec.md`를 현재 코드·씬에 맞춤: 블록 Z 이동 0.25초, 허브 입구(`RoomExit` + 포탈 모델)·구간(`Room.section`)·`ResetScope.Stage`, 중앙 리스폰(`H_Step` 위 `Altar_Center`), 미구현 표시(입구 잠금·[허브로]·튜토리얼 안내·전부 열기 = 13주차), 리셋 순서(GameRoot가 체크포인트를 먼저 정함), 허브③ 블록 칸 수(−Z 4칸 + +X 2칸, 1 m 단위), HUD 타이머 없음, 로드맵 12-D·13 상태, 회귀 테스트 19·20·24 수정 + 29~31 추가, 미정 사항에 허브 입구 포탈 색. CLAUDE.md 8절 디버그 키에 F4.

### 허브 입구는 E로 들어가기 (2026-12-10, 사용자 요청)

- 문제: 2D 몸이 Z 전체라 2D로 광장을 걷다 S1 입구 X(20)를 지나면 바로 들어가 버려 지나갈 수 없었다.
- 코드: `RoomExit.requiresPress`, `PlayerInteractionSensor.Entrance`(닿은 입구 기억), `PlayerController.CanEnter` + `E`(제단이 먼저), `AltarHintText.enterHint` "[E] 들어가기". 스테이지 안 룸 출구는 그대로(닿으면 넘어감).
- MCP: `Exit_S1.requiresPress` 켬, 씬 저장·파일 확인. 플레이 모드에서 2D로 입구 위 조회 → 넘어가지 않음, `Reach` → S1_1 확인.
- 키 선택: 새 키 대신 상호작용 키 `E`(제단과 같은 키). S2·S3 입구도 `requiresPress`를 켠다.

### 허브 도착 지점은 처음 한 번만 (2026-12-10, 사용자 요청)

- `RunStats.PassCheckpoint`: 허브 도착 체크포인트가 들어오면 중앙으로 바꿔 기록 → 도착 지점은 튜토리얼에서 넘어올 때 걸어 들어가는 자리로만, 리스폰은 도착 직후에도 중앙. `StartCheckpoint` → `MoveToStart()`(진행 0 = 시작 룸, 1 이상 = 중앙).
- 확인(플레이 모드, 코드): 새 게임(튜토리얼 없음 → 허브가 시작 룸) 도착 지점에 섬 → 도착 트리거 통과 시 현재 = 중앙 → 낙하 시 (25, 2, 0), 진행 1로 재시작 → 중앙.
- 참고: 도착 직후 떨어지면 시작 벽(입구① 퍼즐) 너머 중앙에 선다. 그 전에 이미 시작 제단으로 3D를 써 본 뒤라 배움은 끝난 상태.

### S2·S3 배치 + 룸 왕복 (2026-12-10, MCP)

- `Levels/Stage2` S2_1~S2_4 (order 4~7, section 3), `Levels/Stage3` S3_1~S3_4 (order 8~11, section 4). 도면 좌표 + `level-redesign.md` 3.1의 변경. `RunStats.rooms` 12개.
- 룸 왕복: S1_2·S1_3·S2_2~4·S3_2~4에 `Exit_Back`(X −1.5, 방향 −1), 앞 룸에 `Checkpoint_Right`(S2_3·S3_3은 `Checkpoint_Ledge` 턱 위). S1_2·S1_3 시작 바닥 X −2까지.
- 허브: `Exit_S2`·`Exit_S3`(E로 들어가기, 포탈 모델), `Altar_Entrance3` 삭제.
- 새 에셋: `Materials/Kenney/M_K_Linked.mat`(청록). 새 `Art/Generated/Chunk_*` 다수(커밋 대상).
- 확인: 체크포인트·제단·스위치·블록 아래 바닥(레이캐스트), 출구 도착지 전부, 플레이 모드에서 입구② → S2 4룸 → S2_4 왼쪽 출구 → S2_3 턱 → 클리어(Result) → 입구③ → S3 → 클리어(FinalResult). 에러 없음.
- **아무도 플레이로 깨 보지 않았다.** 점프 거리, 3D 지름길(깊이 방향 점프), 사다리(S2-2, Ladder_4를 Y 1.4배), 점프대 착지(S3-3), 블록 미는 칸 수(S3-2 −Z 8칸, S3-4 +X 6·−Z 8칸으로 많음), 턱에서 내려오기는 플레이로 확인해야 한다.
- 남은 일: 문양 표시, 허브 입구 잠금, 튜토리얼.

### 플레이 피드백 반영 (2026-12-10, 설계 원칙 기준)

자세한 표는 `level-redesign.md` 3.2.

- 코드: `Puzzle/GhostPlatform.cs` 추가(충돌은 전환 시작, 겉모습은 투영 전환 시점, 리셋 = 2D), `Shaders/GhostOutline.shader` 추가(상자 모서리만, m 단위 굵기), `Puzzle/DimensionLinkedMover.cs` 삭제, `PuzzleSwitch` 블록이 판 안에 다 들어와야 눌림(`blockFitTolerance`), `RoomExit.Destination`, `PlayerController.Entrance`, `AltarHintText` 입구 안내에 스테이지 번호.
- MCP: 머티리얼 `M_K_Moving`(보라)·`M_K_Switch_A/B`(보라)·`M_K_Moving_Plate`(새, 파랑)·`M_K_Linked` → `M_K_Ghost`·`M_GhostOutline`(새). 압력판 연결 이동 오브젝트 5개 파랑. S2-3·S2-4 연동 다리 → `Ghost_Bridge3D`. 제단 6개 삭제. 블록 5개 위치. S2-3/S2-4·S3-3/S3-4 이어지는 땅(`H_Link`·`H_LinkStep`·`Exit_Ledge`·`Exit_LinkBack`·`Checkpoint_Link`·`Checkpoint_Right`). `AltarHintText.enterHint`. 씬 저장·파일 확인.
- 확인(코드로): 유령 발판 2D/3D/리셋 상태, 블록 1 m 어긋남 = 안 눌림·정확히 = 눌림, 출구 8개 도착지, 새 체크포인트 바닥, 블록 아래 바닥·겹침 없음, 콘솔 에러 없음.
- 플레이로 볼 것: 외곽선이 2D 도트에서 보이는지(0.15 m), 디딤(1.75)→이어지는 땅(3.5) 점프, S3-3 오른쪽 체크포인트가 턱 아래(머리 위 2 m), 제단을 뺀 룸의 동선 길이.

### S2-3 되돌아가기 학습 + Kenney 벽 (2026-12-10, MCP)

- S2-3 시작 앞 보라 문(S2-2 소속) ↔ S2-2 3층 위 턱 스위치, 이어지는 땅(`H_Link`·`H_LinkStep`·`Exit_LinkBack`·`Exit_Ledge`·`Checkpoint_Link`·`Checkpoint_Ledge`). S2-3 시작 제단 → `Altar_Yard1` (8, 0, 6). 자세한 것은 `level-redesign.md` 3.2.
- 벽 7개(S1_1·S1_2·S1_3×3·S2_3·S2_4) → 빈 오브젝트 + BoxCollider(원래 크기) + `Visual`(Kenney 바위·상자·벽돌, 콜라이더 제거). 원래 TerrainChunk는 삭제.
- 확인: 출구 4개 도착지, 스위치 → 문, 새 체크포인트 바닥, 시작 → 문 사이 2D 장애물은 디딤판뿐, 벽 겉모습 범위 = 콜라이더, 콘솔 에러 없음. 플레이로는 안 깸.

- 색: 토글 스위치·그 이동 오브젝트를 빨강으로 통일 (`M_K_Moving`·`M_K_Switch_A` = (1, 0.3, 0.3), `M_K_Switch_B` 밝은 빨강). 사용자 결정.

### 튜토리얼 + 키 안내 (2026-12-10)

- 코드: `UI/TutorialHint.cs`(안내 구역: 줄 = 키 아이콘들 + 문구), `UI/TutorialHintPanel.cs`(HUD, 구역 안에 있는 동안 표시), `PlayerInteractionSensor.Hint`(조회 버퍼 8 → 16), `PlayerController.Hint`.
- MCP: Kenney `input-prompts-pixel-1-bit` 흰색 타일 9개를 `Art/Kenney/InputPrompts/key_*.png`로 복사(Sprite, Point, 16 PPU). `Levels/Tutorial` T_1·T_2 + 안내 구역 5개, `RunStats.rooms` 앞에 추가. HUD `TutorialHint`(Box + Row0~2, 아이콘 2 + 문구). `ReadyPanel/ControlsText` 끔. 씬 저장·확인.
- 확인(코드): 진행 0에서 시작 = T_1, 구역마다 문구·아이콘, 구역 밖 = 숨김, T_1 → T_2, T_2 → 허브 도착 지점 + 깬 단계 1 + 이후 리스폰 중앙. 콘솔 에러 없음.
- 플레이로 볼 것: 점프 틈 3 m·1 m 단, 사다리 꼭대기에서 절벽으로 걸어 나가기, 안내 상자 위치·크기(화면 위쪽 가운데), 착시 다리가 2D에서 이어져 보이는지.
- 조정: 키 아이콘 44 → 64 px, 문구 28 → 34. T_2 안내 구역 2개 삭제(차원 설명 없이 제단만, 사용자 결정).

### 배경 숲 (2026-12-10, MCP)

- 사용자 요청: 튜닉 느낌으로 빈 곳 채우기, 2D에서 가리지 않게 배경만. 명세 3.6(배경 = 룸 가장 뒤 +10 m 이상, 콜라이더 없음, 푸르고 흐리게)에 맞춤.
- 룸 14개마다 `Background` 자식: 가까운 줄(Tree·Pine·TreeHigh, 0.9~1.3배, 2.2 m 간격, +10~15 m)·먼 줄(둥근 나무 포함, 1.5~2.1배, 3 m 간격, +20~28 m). 총 622개, 그림자 끔. 새 머티리얼 `M_K_BG_Near_Forest/Platformer`, `M_K_BG_Far_Forest/Platformer`(Kenney 머티리얼 복사 + 색 곱하기).
- 렌더 캡처로 2D·3D 확인: 2D에서 바닥·벽이 숲보다 또렷함. 처음 버전(크고 초록)은 바닥과 섞여 줄이고 푸르게 고침.
- 안 한 것: 튜닉의 따뜻한 빛·틸트 시프트(피사계 심도)·플레이 구역 앞쪽(카메라 쪽) 장식, 패럴랙스.

### 아래 숲(심연) + 빈 곳 색 (2026-12-10, MCP, 튜닉 참고 이미지)

- 하늘 `M_Sky` `_GroundColor` (0.7, 0.8, 0.88) → (0.2, 0.32, 0.32): 3D 발판 아래 빈 곳·2D 지형 아래 띠가 옅은 하늘색 대신 짙은 숲색.
- 룸 14개마다 `Abyss` 자식: 아래에서 솟은 큰 나무(Pine·TreeHigh·Tree, 2.4~3.6배, 5 m 격자 ± 흔들기, 룸 Z 범위 −16 ~ +8). **꼭대기는 그 룸 지형 바닥(이동 오브젝트·블록 제외) −0.4 m 아래**라 2D에서 길을 가리지 않고 지형을 뚫지 않음. 총 1589개, 그림자 끔, Batching Static, 머티리얼 `M_K_Abyss_Forest/Platformer`(초록빛 청록, GPU 인스턴싱).
- 배경 숲 622개도 Batching Static.
- 렌더 캡처로 2D(T_1·S2-3)·3D(허브·S2-3) 확인.
- 볼 것: 프레임(나무 약 2200개), 2D 틈 아래 나무 꼭대기가 "떨어져도 되는 바닥"으로 보이는지, 승강 발판이 아래 숲을 뚫고 올라오는 모습.

### 숲 다시 배치 + 지금 룸만 켜기 (2026-12-10)

- 문제(사용자): 프레임 하락, 뒤 숲 나무가 공중에 떠 있음(3D에서 밑동이 맵 높이에 보임).
- 원인: 카메라 far clip 1000 m라 모든 룸 나무(약 2200개)를 그림. 뒤 숲 밑동 Y −5 근처.
- 코드: `FX/RoomDecorCulling.cs` — 지금 룸(`RunStats.CurrentRoom`)의 장식 묶음만 켬. `GameRoot`에 붙이고 28개 묶음 연결.
- MCP: 장식 다시 깔기. `Abyss` 7 m 간격, `Background`는 키 큰 나무(Pine·TreeHigh)를 아래 숲에서 뿌리내려 꼭대기만 길 뒤로(가까운 줄 +9~13 m 꼭대기 Y 2~6, 먼 줄 +16~22 m 꼭대기 5~9). 총 1160개, 한 번에 켜지는 건 룸당 51~161개. 뒤 숲 머티리얼 GPU 인스턴싱.
- 남은 것: 룸 이동 슬라이드 동안 떠나는 룸 장식이 바로 꺼짐(보이면 연출 끝에 끄기로).

### 3D 프레임·허브 절벽·남은 기능 (2026-12-10)

- **3D 프레임**: 장식 숲이 화면을 덮어 그림자(소프트, 2048)·SSAO를 픽셀마다 계산. `WorldLit`에 `_Backdrop` 토글(키워드 `_BACKDROP`, 그림자·SSAO 안 받음) 추가, 장식 머티리얼 6개에 켬. SSAO 절반 해상도(`PC_Renderer` Downsample). 에디터 렌더 시간 측정은 잡음이 커서 수치 비교는 못 함 → 플레이로 확인 필요.
- **허브 떠 보임**: 허브 지형 11개 바닥을 Y −14까지 내려 아래 숲에서 솟은 절벽으로(TerrainChunk height +12~14). 절벽과 겹치는 아래 숲 나무 48개 삭제.
- **허브 입구 잠금**: `RoomExit.requiredCleared`·`lockedVisual`·`Locked`(잠기면 `Reach` 무시), `PlayerController.CanEnter`에 잠금 확인, `AltarHintText.lockedHint`. 입구 ①·②·③ = 1·2·3, Kenney `lock` 3.5배. 명세는 문(콜라이더)이었지만 2D에서 광장을 막아 자물쇠로(명세 갱신).
- **일시정지 [허브로]**: `GameRoot.ReturnToHub`가 스테이지 안 `Paused`도 받음(기록 저장 안 함). `StatePanelSwitcher.pauseHubButton`(스테이지 안에서만). `PausePanel/ReturnToHubButton` 맨 아래(−180), OnClick → `GameRoot.ReturnToHub`.
- **디버그 F5**: 깬 단계 = 마지막 스테이지 직전(입구 전부 열림).
- **문양**: 별·하트·보석을 원인 스위치 위와 문 앞면에.
- 확인(코드): 깬 단계 1에서 ① 열림·② 잠김(자물쇠 보임, Reach 무시), 잠김 문구, 스테이지 안 일시정지에 [허브로] 보임 → 허브 중앙·timeScale 1·기록 그대로, 허브 일시정지에선 숨김·무시. 캡처로 문양·자물쇠 확인. 콘솔 에러 없음.
- 주의: 작업 중 사용자가 플레이 중이라 플레이를 멈춤(재컴파일 오류 방지).

### 남은 연출·기능 전부 (2026-12-10)

- **사운드**: `Docs/tools/gen_sfx.py`로 합성한 `Audio/SFX_DimFill·DimRelease2D·DimRelease3D·Blocked·BlockScrape·BlockStop.wav`. `DimensionFX`(채우기·풀어내기), `AltarHintText`(막힘 경고, TODO 해소), `PushableBlock`(긁힘·멈춤)에 AudioSource(2D 소리)와 클립 연결.
- **블록 연출**: 먼지 파티클 `Dust`(`M_Dust`, Particles/Unlit) — `Prefabs/Level/PushableBlock`에 추가. 멈출 때 흔들림 `stopShakeTime` 0.12초.
- **가림 투명화**: `FX/OcclusionFader`(GameRoot, World 마스크), `WorldLit`에 `ClipDither`(베이어 4x4).
- **2D 팔레트 24색**: `PixelGrid`에 `_PaletteTex`·가장 가까운 색(감마 근사 거리). `DimensionFX`가 2D 1 / 3D 0을 풀어내기 시작에 바꿈. 팔레트는 룸 12곳 2D 캡처로 `Docs/tools/gen_palette.py`(18색 + 선명한 규칙 색 6색).
- **카메라 도트 스냅**: `CameraController.smoothPosition`(따라가기) → 2D 직교에서 화면 위치만 도트 크기 단위로 반올림.
- **유령 발판 마무리**: 사라질 때(0.5초) 위 블록 `ReturnToStartWithMark`, 2D 전용 발판은 `AnyTwoDOnlyOverlaps`로 3D→2D 검사에 포함(`PlayerBody.Body2DBounds`).
- 확인(플레이 모드 코드): 시작 시 팔레트 1, 블록 밀기 → 소리·먼지 재생, 유령 다리 위 블록 → 시작 자리로 복귀, 2D 전용 겹침(다리 관통 true, 위 false). 캡처로 2D 팔레트·3D 디더 확인. 콘솔·셰이더 에러 없음.
- 남은 일: 실제 플레이로 소리 크기·팔레트 느낌 확인. `Prefabs/PushableBlock.prefab`(씬 미사용, 옛 프리팹)은 소리·먼지 연결이 없어 쓰면 Awake 에러.

### 3D 빛 — 튜닉 느낌 (2026-12-10)

- 튜닉 배경 작업 때 빛은 빼 두었던 것을 넣음(사용자 지적).
- 메인 라이트 따뜻한 색·1.3·(40, 330)·그림자 0.8, 환경광 Skybox → Trilight 차가운 색.
- `DimensionShadows`: `cameraData`(Main Camera에 `UniversalAdditionalCameraData` 추가)로 3D에서만 후처리 켬, 안개 3D 30~110 m(2D는 씬 값 복원).
- 전역 Volume `PostFX3D` + `Settings/VP_3D.asset`(가우시안 DOF, 빛 번짐 1/4 해상도).
- 확인: 허브·S2-3 3D 캡처(따뜻한 윗면, 푸른 그늘, 먼 숲 안개·흐림). 2D는 조명·후처리를 쓰지 않아 변화 없음.
- 남은 일: 3D 프레임 재확인(후처리 추가분). 안개 색(0.7, 0.8, 0.88)은 2D와 같이 써서 바꾸지 않음 — 먼 숲이 회색으로 바래 보이면 조정.

### 배경 다양화 + 허브·스테이지 일관성 점검 (2026-12-10)

- **배경**: nature-kit 18개 복사(`Art/Kenney/Nature`). 룸마다 배경·아래 숲 나무의 35%를 바위 첨탑으로, 그중 60%에 유적·큰 버섯을 얹음. 머티리얼 `M_N_*` 18개(회청록, 밝기만). 처음 색(흙 갈색)이 2D 팔레트에서 지형 주황으로 바뀌어 발판처럼 보여 회청록으로 고침(원칙 13).
- **절벽 일관성**: 스테이지·튜토리얼이 얇은 판(바닥 −2)이라 3D에서 떠 보였음 → `TerrainChunk.visualSkirt`(겉모습만 아래로) 추가, 아래가 빈 덩어리 45개만 −14까지(처음 53개에 걸린 이동 오브젝트·유령 발판 8개는 되돌림). 절벽과 겹친 아래 숲 장식 삭제.
- **바닥 장식**: 허브·S1만 꺼져 있던 윗면 장식(풀·꽃)을 켬(24개). 모든 룸에서 제단·스위치·압력판·출구·사다리·체크포인트·블록·점프대 1.5 m 안 장식 27개 삭제(조작 물체가 묻히지 않게).
- **벽**: 허브 `W_Start`만 TerrainChunk였던 것을 스테이지 벽과 같은 Kenney 칸 쌓기(34칸)로. 콜라이더 월드 경계 그대로.
- **점프 점검**(틈 2.6~3.3 m, 단차 1.3~1.8 m 자동 검사): T_1 첫 점프가 명세 한계 3.0 m → `G_Mid`를 0.5 m 당겨 2.5 m(원칙 6, 튜토리얼). S1_2 `W_Front`→`H_High` 2D 3.0 m는 퍼즐 경로라 유지.
- 확인: 룸 14개 2D·3D 캡처, 플레이 시작 콘솔 에러 없음.
- 남은 일: 실제 플레이로 3D 프레임(장식 수는 비슷, 머티리얼 종류 증가), 바위 첨탑이 늘린 모양이라 가까이서 길쭉해 보이는지.

### 떠 보이는 배경 빼기 (2026-12-10)

- 바위 기둥 위 유적·버섯 188개 중 172개가 뾰족하거나 기운 꼭대기에 걸쳐 떠 있었음 → 임시 MeshCollider로 밑면 5점(가운데 + 네 모서리 안쪽)을 아래로 쏴서 4점 이상 0.9 m 안에 닿는 16개만 남기고 삭제. 밑동이 Y −10보다 위인 배경 1개 삭제.
- Kenney 벽 6개(S1_1·S1_2 `W_Front`·S1_3 `W_1`·`W_2`·S2_3·S2_4)가 바닥 끝 빈 곳에서 Y −2(−2.5)에 끊겨 절벽 옆에 매달려 보임 → 칸을 Y −14까지 더 쌓고 콜라이더도 같이 늘림(보이는 것 = 밟히는 것, 아래는 낙하 구간). 이동 오브젝트·블록·유령 발판과 안 겹침 확인. 바닥 위에 선 S1_3 `W_3`은 그대로.
- 절벽 규칙을 고침: "아래로 뻗은 것이 있으면 제외" → "그 X 범위 아래에 **밟을 윗면**이 있거나 이동 오브젝트·블록·유령 발판이 있으면 제외". S1_2 `G_Yard` 추가.
- 그대로 둔 것: 아래 길 위에 떠 있는 높은 턱(`H_High`·`H_Ledge`·`H_Link` 등 12개)은 플레이 발판이라 유지(아래를 채우면 2D에서 아래 길 위가 꽉 차 보임).

### UI 에셋 입히기 (2026-12-11, MCP)

- Kenney 팩(CC0)에서 쓰는 것만 `_Project/Art/Kenney/`로 에디터 복사(Point 필터).
  - `fantasy-ui-borders` → `FantasyBorders/fb_panel`(채움, 어두운 반투명으로 칠함), `fb_border`(흰 장식 테두리), `fb_divider`(제목 양옆 구분선). 9-slice 16 px, 2배 크기
  - `game-icons` → `UI/icon_*`(버튼 아이콘, 최종 결과 트로피)
  - `input-prompts-pixel` → `InputPromptsColor/key_*`(튜토리얼 안내 키 7개 교체)
  - `ui-pack-pixel-adventure`는 리본·나무판을 입혀 봤으나 사용자 피드백(어울리지 않음)으로 빼고 파일도 지움
- 씬: 타이틀 글자 + 양옆 구분선, 모든 버튼·창·튜토리얼 안내 상자 = 어두운 칸 + 흰 테두리, 창 제목 연두 글자, 결과 글자 흰색.
- 남은 일: 타이틀 글자 "메인 타이틀"은 제목이 정해지면 바꿈.

### 글꼴 Neo둥근모 (2026-12-11, MCP)

- `Fonts/neodgm.ttf` + TMP 에셋 `Fonts/neodgm Pixel.asset`(래스터 힌팅, 16 px, padding 2, 아틀라스 Point, 동적·빌드 시 동적 데이터 비움). 씬 TMP 글자 26개 전부 교체, 크기는 16 배수로 반올림(굵게 끔).
- OFL 1.1 고지: 타이틀 화면 아래 저작권 한 줄(`FontCredit`), 라이선스 전문은 `Assets/StreamingAssets/Licenses/neodgm-LICENSE.txt`(빌드 폴더에 그대로 복사됨). 안내: https://neodgm.dalgona.dev/embedding_fonts.html
- NotoSansKR는 이제 씬에서 안 씀(파일은 남김).

### 일시정지 배경 어둡게 (2026-12-11)

- `PausePanel` 검은 막 알파 0.59 → 0.75 (채도 빼기를 먼저 해 봤으나 사용자 피드백으로 명도만 낮춤, 셰이더 변경은 되돌림).

### 머리 위 안내 가독성 (2026-12-11)

- `AltarHintText` 문구를 말풍선 `HudPanel/HintBubble`(어두운 칸 + 흰 테두리, 크기 자동 맞춤) 안에 넣음. 코드는 말풍선을 머리 위로 옮기고 문구가 없으면 숨김(`bubble` CanvasGroup).
- `[E]`·`[F]`는 글자 그대로 두고 연두색(#B8DB8C, 창 제목과 같은 색)으로 강조. 키 그림 스프라이트를 넣어 봤으나 사용자 피드백으로 글자로 되돌리고 파일 삭제.
- 잠김 문구 "{1}을 먼저 깨세요" → "{1}부터 깨세요"(스테이지 2을 → 조사 어색함).

### 손맛·주변 움직임 (2026-12-11)

- `Player/PlayerJuice.cs`(Player 프리팹 루트): 점프 순간 스프라이트 늘이기(0.8 × 1.25), 6 m/s 이상으로 떨어져 착지하면 누르기(1.3 × 0.75), 빠르게 원래 크기로. 점프(10알)·착지(10알) 때, 걷는 동안 0.12초마다 1알 발밑 먼지(`Player/Dust`, 블록 먼지 복사본을 작게, 흙빛 회색 반투명 — 흰 먼지는 사용자 피드백으로 바꿈).
- `PuzzleSwitch`: 토글 스위치를 밟으면 버튼이 눌렸다 올라옴(`toggleDipTime` 0.25초, 깊이는 `pressDepth`). 압력판은 원래대로 눌린 동안 내려감.
- `WorldLit.shader`: `_WindStrength`·`_WindSpeed`(기본 0 = 안 흔들림), 모든 패스에서 같은 위치. 플레이 구역 풀·꽃 68개만 `M_Kenney_Forest_Wind`·`M_Kenney_Platformer_Wind`(세기 2.5)로 교체. 배경 나무는 정적 배칭이라 오브젝트 공간이 없어 제외.
- 셰이더 위 오래된 TODO(디더 투명화, 이미 완료) 주석 정리.
- 먼지 고침(사용자 피드백: 티가 안 남, 사라질 때 흰색): `Dust`가 `Player` 레이어라 땅에 묻히면 흰 실루엣으로 그려졌음 → Default 레이어. 중력 0, 불투명 흙색, 크기 0.25~0.45 m로 옆으로 퍼지며 줄어 사라짐, 점프·착지 16알, 걷기 0.08초 간격(Player 프리팹 값).

### 타이틀 [튜토리얼] 버튼 (2026-12-12, 사용자 요청)

- 진행이 저장되면 [게임 시작]이 허브에서 시작해 튜토리얼을 다시 볼 수 없었음. `GameRoot.StartTutorial()` 추가: 진행과 관계없이 튜토리얼 첫 룸에서 시작(`RunStats.MoveToStart(tutorial)`). 진행 저장은 바뀌지 않는다. 명세 2.2 Ready 반영.
- 타이틀 버튼 나눔: 진행 0이면 [게임 시작], 1 이상이면 `SavedGameButtons` 묶음([이어하기]·[새로 하기]·[튜토리얼]) (`StatePanelSwitcher`). [새로 하기]는 확인 창 → `GameRoot.NewGame()` → `RunStats.ClearProgress()`(우리 키만 삭제, `F4`도 이걸로 바꿈 — `DeleteAll`은 Unity 해상도 설정까지 지움). 명세 6장 "진행 초기화" 해결.
- 사람이 할 작업(MCP 연결 안 됨): 아래 "타이틀 버튼 배치" 단계.

#### 타이틀 버튼 배치 (사람이 할 작업)

1. `ReadyPanel` 아래 Create Empty `SavedGameButtons`(가운데, 0,0). 그 안에 `ContinueButton`(이어하기, Y −230, `StartGame`), `NewGameButton`(새로 하기, Y −320, `NewGameConfirm.SetActive(true)`), `TutorialButton`(튜토리얼, Y −410, `StartTutorial`). `StartButton`(게임 시작, Y −260)은 밖에.
2. 확인 창 `NewGameConfirm`: `PausePanel` 복제(Canvas 맨 아래 — `ReadyPanel`은 100×100이라 그 안에선 어두운 배경이 화면을 못 덮음, 꺼 둠), 문구 + [예](`SetActive(false)` + GameRoot `NewGame`)·[아니요](`SetActive(false)`).
3. `StatePanelSwitcher`: Start Button ← `StartButton`, Saved Game Buttons ← `SavedGameButtons`.
4. 씬 저장.


### 타이틀 배경 (2026-12-12, 사용자 요청, MCP)

- 타이틀 화면에서 메인 카메라가 `Levels/Title/TitleView` 자리에 3D 렌즈(FOV 35)로 선다(`CameraController.titleView`). 카메라를 하나 더 두지 않아 렌더러·도트 설정이 그대로다. 게임을 시작하면 전체 리셋이 플레이어 자리로 다시 붙인다.
- 타이틀 전용 장면 `Levels/Title`(X −500, 플레이 중엔 안 보이는 곳): 허브 `Background`·`Abyss` 복사본, 떠 있는 섬 3개(`TerrainChunk`, 절벽 `visualSkirt` 14), 겉모습만 복사한 제단·포탈 깃발(빛 조각)·캐릭터(Owlet 정지 프레임, 카메라 쪽으로 Y 35° 회전). 룸이 아니라 `RoomDecorCulling`에 안 넣었다(항상 켜짐).
- `TitleView`: 회전 (25, 35, 0), 초점 (−475, 0.5, 2)에서 34 m. 위쪽 제목 글자·아래쪽 버튼 자리를 비우게 잡았다.
- 제목 글자·양옆 장식 Y 260 → 200 (사용자 요청).
- **타이틀 2D↔3D 자동 전환** (사용자 요청): `Dimension/TitleDimensionLoop.cs`(GameRoot에 붙음)가 타이틀 동안 `holdTime`(5초, 교수님 확인용으로 짧게)마다 실제 차원 전환을 요청한다. 카메라는 타이틀에서 플레이어 대신 `TitleView`(3D)·`TitleView2D`(직교, 섬 정면 Z −60) 사이를 보간한다. 전환 연출(격자·빛·그림자)은 게임과 같고, 타이틀에서만 효과음을 끈다(`DimensionFX`).
- 카메라 올림·천천히 움직이기 (사용자 요청): 3D 시점 각도 25° → 32°(더 내려다봄, 화면 위 하늘 띠도 사라짐). `Levels/Title`의 `Animation`(legacy)이 `Art/Title/TitleCameraDrift.anim`(24초 반복)으로 `Orbit3D`(3D 시점 부모, 옆으로 ±1.5 m·위로 0.6 m)·`Pan2D`(2D 시점 부모, 옆으로 ±0.8 m)를 움직인다. 카메라는 매 프레임 이 자리를 읽고, 2D는 도트 격자에 맞춘다(`SnapToDots`).
- 섬은 2D에서 딱 이어지지 않게 둔다: 착시 다리의 "아하"는 튜토리얼 몫(설계 원칙 3).
- 확인(MCP, 플레이 모드 프레임 단위): 5초마다 전환, 3D 차례는 빛·그림자·안개 켜짐. 3D 차례에 [게임 시작] → 2D·카메라·플레이어·전역 셰이더 값(픽셀 6, 2D 팔레트, 빛 0) 모두 정상, 오류 없음.

## 이동 템포 조정 (2026-12-14)

- "이동이 루즈하다" 피드백. 반응(즉시 가속·감속 60)은 문제없고 원인은 속도·체공 시간.
- 이동 5 → 6 m/s, 꼭대기까지 0.4 → 0.33초(중력 36.7/55, 초속 12.1). 속도 × 체공이 그대로라 점프·점프대 거리 약 3.6 m 유지 → 배치 영향 없음.
- 반영: `spec.md` 3장 수치표, CLAUDE.md 8절, `PlayerMovementConfig.cs` 기본값.
- 사다리 오르기 3 → 4 m/s(걷기 비율 0.6 → 0.67, 4 m 사다리 1.3 → 1초). 사다리 뛰어내리기는 이동·점프 값을 그대로 써서 따로 바꿀 것 없음.
- 룸 이동 카메라 밀려 들어오기 0.8 → 0.4초(에셋이 명세 0.5와 달리 0.8이었음). 입력이 막히는 시간이 약 1.3 → 0.7초.
- 안개 바다: 평평한 판 `FogFloor`(Y −5) + 뭉게구름 판 `FogFloor_Puffs`(Y −4) + 셰이더 `Game/FogFloor`(깊이 차로 부드럽게). 오브젝트에 입히는 높이 안개 시도는 사용자 피드백으로 되돌림.
- 에셋 값 반영 완료(사용자): PlayerMovementConfig 6·0.33·4, DimensionTransitionConfig 0.4, Owlet Climb 1.33·Run 1.2, 타이틀 TitleView2D 위치.
- S2-3·S2-4·S3-4 시작 갇힘 수정: 떠 있던 디딤 `H_LinkStep`(바닥 위 0.8 m, 캐릭터 1.6 m)은 밑으로도 못 지나가고 `H_Link` 천장 때문에 올라서지도 못했다. 디딤 하나로는 둘 다 안 돼 높은 단 `H_LinkStepHigh`(윗면 2.8·아랫면 1.8) + 낮은 단 `H_LinkStepLow`(윗면 1.4)로 나눔, `H_Link` 폭 6. 자리를 위해 룸 나머지(다른 룸 소속 문 포함, 이동 오브젝트 B 위치·카메라 경계·G_Start 폭 함께)를 오른쪽으로: S2-3 +8, S2-4 +3, S3-4 +5. 사다리 시도·문/벽 7 m는 되돌림(높이 5). 배경·아래 숲은 미는 지점 오른쪽만 밀어 그 자리에 나무 간격이 조금 빔.
- 허브 2D 겹침: `Switch_Stair` X 40.05 → 35.5(압력판 `Plate` X 39.9~42.1과 2D에서 겹쳐 함께 눌림). 허브 상호작용 트리거끼리 X 간격 0.8 m 미만 없음 확인(`Plate`·`Altar_Plaza`는 딱 0.8).
- **남은 일**: 플레이로 S2-3 낮은 단 → 높은 단 → `H_Link` → S2-2 턱 왕복, 높은 단 밑 걷기, S2-4·S3-4 시작 통과 확인. 플레이로 착시 없이 못 건너야 하는 틈 확인, 걷기 애니메이션 발 미끄러짐 확인.
- **허브 동선 최적화 + 잠긴 길 숨기기 (12-15)**: 광장 축소·띠/광장 북/부두 끝/테라스 제단 삭제, ③ 블록 퍼즐을 남쪽 부두 옆으로, 중앙 리스폰 X 18. 경로 S1 34→20, S2 35→29, S3 41→27 m. 배경·절벽 장식 X 압축·Z 당김(지형과 겹친 장식 8개 삭제). `RoomExit.unlockedPath`(잠긴 동안 부두·테라스·깃발 끔), 자물쇠는 부두 시작 자리로. 플레이 확인: 진행 2에서 S3 부두만 꺼지고 자물쇠 표시, 콘솔 에러 없음.

- **플레이 영상 피드백 수정 (12-15)**: ① 3D에서 위·아래로만 걸을 때 스프라이트 좌우가 뒤집힘 → `PlayerSpriteBillboard.flipDeadZone` 0.2(화면 좌우 성분이 작으면 지금 좌우 유지). ② 높은 턱에서 화면 위가 빡빡함 → 카메라 경계 위쪽 S2-2 14→18, S3-3 13→15(전체 룸 검사: 가장 높은 발판 + 5.5 미만인 곳만). ③ S2-2 턱에서 오른쪽으로 가면 S2-3 바닥에 도착 → 아래 출구(8.5~11.5)와 턱 출구(11.5~)가 맞닿아 2D에서 둘 다 닿음, 아래 출구를 8.5~11로. ④ 3D에서 디딤이 Z 8 m 벽처럼 보임 → S2-3·S2-4·S3-4의 H_Link·Checkpoint_Link·Exit_LinkBack을 Z −3(깊이 2), 디딤 두 단을 깊이 3(Z −4~−1)으로. ⑤ S2-3→S2-2·S2-4→S2-3·S3-4→S3-3 이어지는 땅으로 돌아가면 공중에 튀어 나옴 → 출구에서 '뛰어 있던 높이'를 플레이어 Z 바로 아래로만 재서, 2D로 다른 깊이의 `H_Link` 위에 서 있으면 그 아래 바닥(3.5 m 아래)까지를 점프 높이로 봄. `PlayerBody.StandingY`가 2D면 Z 전체(2D 몸 길이)에서 가장 가까운 윗면을 보게 함(H_Link 위 2D 측정 3.5 → 0).

- **스위치·입구 반응, 배경음악 (12-15, 사용자 요청)**: `gen_sfx.py`에 `SFX_SwitchOn·SwitchOff·StageEnter` 추가(기존 소리 그대로 확인), `gen_bgm.py` → `BGM_Calm.wav`(Streaming·Vorbis). `PuzzleSwitch` 상태가 바뀔 때 소리, 스위치·압력판 머티리얼 A는 짙게·B는 밝게(같은 색 계열, 밝기 차이). `RoomExit.PlaySelected` + `GameRoot.EnterStage`(0.6초 고정·소리·빛 조각·깃발 커짐 후 들어감). MCP: 스위치 12개·입구 3개 연결(소리는 Main Camera AudioSource 공유), `BGM` 오브젝트(반복·자동 재생). 플레이 확인: BGM 재생, 연출 후 깃발 크기 복귀, 에러 없음. 이어서 타이틀·게임 곡 분리: `BGM_Title.wav` 추가(`gen_bgm.py`를 두 곡 함수로, BGM_Calm은 같은 파일 확인), `FX/MusicPlayer.cs`(BGM 오브젝트, 자동 재생 끔). 플레이 확인: 타이틀에서 BGM_Title 재생.

- **나머지 효과음 + 결과 화면 (12-15, 사용자 요청)**: `gen_sfx.py`에 `SFX_Jump·Land·RoomTravel·Clear·MoverMove·UIClick` 추가(기존 소리 그대로 확인). 코드: `PlayerJuice`(점프·착지), `GameRoot`(룸 이동·클리어, `ResultShowTime` 공개), `TriggeredMover`(출발), 새 `UI/ResultCountdownText`. MCP: 전부 Main Camera AudioSource로 연결, 이동 오브젝트 13개, 버튼 14개 `OnClick`에 `PlayOneShot(SFX_UIClick)`. 결과 화면: 버튼 두 개가 꺼져 글자가 카드 위로 쏠려 있던 것을 내리고(80·0·−70) 아래에 `CountdownText`(−150, 24pt, 흐리게). 화면 문구 "허브" → "광장"(카운트다운, 일시정지 [광장으로]). 플레이 확인: 결과 화면 배치·카운트다운 표시, 에러 없음.

- **제목 확정 (12-15)**: **Owlet's View**(시점 전환 + 주인공 부엉이). 타이틀 화면 `ReadyPanel/TitleText`, 명세·CLAUDE.md 반영. Player Settings의 Product Name은 그대로(바꾸면 `PlayerPrefs` 저장 위치가 바뀌어 진행·기록이 사라짐).

- **스테이지 입장 연출 (12-15, 사용자 요청)**: 입구 선택 연출 뒤 페이드 아웃 → 스테이지 첫 체크포인트에 바로 섬(걸어 들어오기 없음) → 페이드 인 + "Stage N" 배너. `UI/StageIntro.cs`(덮개·배너, 메인으로 나가면 지움), `GameRoot.EnterStageRoutine`. MCP: Canvas/`StageIntro`(Fade·Banner/Text, PausePanel 바로 아래 순서), GameRoot 연결. 타이틀 제목 양옆 장식을 제목 폭에 맞춰 ±424로. 플레이 확인: S1 입구 → S1_1 체크포인트에 바로 섬, 배너 모양, 에러 없음. 이어서 스테이지 첫 룸 체크포인트가 룸 왼쪽 끝(+1.5 m)이라 화면 왼쪽 끝에 서던 것을 오른쪽으로: S1-1 X 205.5, S2-1 505.5, S3-1 903.5(제단·벽과 안 겹침, 아래 바닥 확인). 낙하 리스폰도 같은 자리. 입구를 고른 동안 제자리 걷기(`PlaceAndWalk`)로 고정해 걷는 애니메이션이 나오던 것 → `PlayerController.Hold()`(`IsHeld`: 고정·입력 차단만, 리셋에서 풀림). R·입구 재진입도 막음.

- **타이틀 [종료] (12-15, 사용자 요청)**: `GameRoot.QuitGame`. MCP: `ReadyPanel/QuitButton`(튜토리얼 버튼 복제, OnClick = QuitGame + 클릭음) Y −410, 위 버튼들을 90씩 올림(이어하기 −140·새 게임 −230·튜토리얼/게임 시작 −320). 플레이 확인: 버튼 배치, 누르면 플레이 모드 꺼짐.


## 검토·최적화 (2026-12-15)

- **허브 ③ 퍼즐 막힘 수정**: 블록(X 24~26, Z −8~−6)을 −Z로 밀려면 블록 뒤(Z −5.4)에 서야 하는데 광장이 X 24에서 끝나 설 바닥이 없었다. `G_Plaza` 폭 17 → 19(X 7~26). 블록 경로·밀 자리 바닥 레이캐스트로 확인.
- **블록 막힘 소리**: 못 미는 방향으로 밀면 떨림과 함께 `SFX_Blocked`(`PushableBlock.failClip`, 블록 6개·프리팹 2개 연결).
- **최적화**: 움직이지 않는 지형 덩어리·벽 겉모습 렌더러 382개에 Batching Static(바람 머티리얼 51개, 이동·블록·스위치·입구·제단·점프대·애니메이터 아래는 제외). 플레이 시 정적 배칭 545개. Quality 두 단계 모두 VSync 켬(전에는 프레임 제한 없이 GPU를 다 씀). 코드 쪽은 프레임마다 도는 검사가 모두 NonAlloc·캐싱이라 손대지 않음. 장식 숲은 이미 `RoomDecorCulling`으로 현재 룸만 켬.
- **문서**: 명세 제목·입장 흐름·[광장으로]·결과 카운트다운·블록 막힘 소리·로드맵·6장 제목 확정 반영.
- **사다리 (12-15)**: 그림을 0.6 m 늘림(꼭대기에서 떠 보임). 기둥 끝이 2D 도트 칸 가운데에 걸려 왼쪽 4도트·오른쪽 2도트로 보이던 것을 사다리 X −1/30 m 옮겨 양쪽 3도트로(1080p 기준, 화면으로 확인).
- **걸림·튐 (12-15)**: 걸으며 속도·높이를 재서 확인. 순간 올라서기(`StepRise`)는 어색해서 되돌림.
  - 지형 이음새(허브 x 7·11, z ±6 등)마다 위로 튀고 속도가 줄던 것: 서 있을 때 바닥 위 3 cm에 떠 있게 함(`groundHover`). 고친 뒤 걸어 보는 측정은 못 함.
  - 제단(0.15 m): 윗면은 그림 높이 그대로, 둘레에 보이지 않는 경사 0.4 m(`Art/Generated/AltarRampCollider.asset`, `Altar.prefab`). 토글 스위치 7개: 충돌 윗면을 바닥 높이로.
- **가림 투명화** 0.7 → 0.875. **점프대 색** 연두 → 진한 올리브 녹색(`JumpPad.mat`).

## S3-5 추가, 사다리, 클리어 깃발 (2026-12-15)

- **클리어 깃발**: 2D 카메라 경계 끝에 걸려 안 보이던 것. 경계 오른쪽을 S1-3 454, S2-4 857, S3-4 1247로.
- **S3-4**: `H_LinkStepHigh/Low` 삭제 → `Ladder_Link`(X 1205). 오른쪽 끝을 1250까지 늘려 `Exit` → S3-5, `Checkpoint_Right` 추가. 포탈은 S3-5로 옮김.
- **S3-5** (X 1300~1362, order 12, 모든 기믹 종합). 스위치 → 결과: `Plate`(블록을 +X 4칸, +Z 2칸) → `M_Door` 위로 6 m, `Switch_Bridge` → `M_Bridge` Y −6 → 4. `RunStats.rooms`·`RoomDecorCulling`에 등록, 안개 판을 X 1530까지 늘림.
- **튜토리얼 사다리**: 오르기 최고 높이 6.39 → 6.9(위 발판 6 m에 걸어 나갈 수 있게).
- 확인: 출구·스위치 연결, 2D 상호작용 겹침 0. **플레이로 깨 보지는 않음.**

## S3-5 재배치, 마당 축소, 장식, 전체 시뮬레이션 (2026-12-15)

- **S3-5 재배치**: 앞 절의 배치를 대체. 차원 블록 4개(`Ghost_Wall2D`, `Ghost_Bridge3D`, `Ghost_Step2D`, `Ghost_Step3D`)를 길목에 두어 전환해야 지나간다. `Plate` → `M_Door`, `Switch_Bridge` → `M_Bridge`. 중간 체크포인트 `Checkpoint_Ledge`(턱 위).
- **블록 마당 축소**(가로 × 깊이): S3-2 18×16 → 9×7, S3-3 12×16 → 12×7(위 턱 깊이 14 → 9, 체크포인트 Z 6 → 2), S3-4 18×18 → 12×7.
- **튜토리얼 시작 지점**: T-1 체크포인트 X 1.5 → 5.5 (S1·S2 첫 룸과 같게).
- **장식**: 룸마다 `Decor`(풀·꽃·버섯, 옆면 바위), `Background`에 유적 조각(`N_Ruin`). 콜라이더 없음, `RoomDecorCulling`에 등록.
- **전체 시뮬레이션**: 씬 콜라이더를 뽑아 이동 수치로 모든 경로를 찾는 오프라인 계산(게임을 실제로 플레이한 것은 아님). 15개 룸 모두 깨짐, 되돌아가기 길 이어짐. 찾아서 고친 것:
  - S2-1: 스위치 없이 문 옆으로 뛰어넘음 → 문 깊이 2 → 4.
  - S2-2: 2D로 걷기만 해도 첫 스위치가 눌림 → 가림막 뒤(X 13, Z 7)로 옮겨 3D가 필요.
  - S3-1: 블록을 안 밀고 뛰어넘음 → 블록 3 m 왼쪽(X 10)에서 시작.
  - S3-2·S3-4: 3D로 문 옆 허공을 돌아감 → 문 깊이 6(문양 문 포함).
- 남은 일: 사람이 처음부터 끝까지 플레이.
- **T-2 제단을 꼭 쓰게**: 제단 뒤에 벽 `W_Wall`(X 24~25, 높이 5), 앞쪽에 옆길 `G_Side`(X 22~28, Z −3~−1). 계산으로 확인: 제단 없이는 출구에 못 감, 쓰면 감.
- **점프대 색**: 진한 올리브 녹색 → 연분홍(`JumpPad.mat`, 1 / 0.66 / 0.78). 잔디에 묻혀 안 보이던 것.
- **룸 출구 빛기둥**: 3D로 바꾼 뒤 어디로 갈지 안 보이던 것(T-2). `RoomExit.prefab`에 `ExitGlow`(새 셰이더 `LightBeam.shader`), 룸 출구 27곳 모두 켬(`Exit_Back` 10곳은 절반으로 옅게), 허브 입구 3곳은 끔.
- **풀이 날아다니던 것 수정**: `Surface_Top_*` 프리팹 6개가 Batching Static이라 플레이에서 메시가 합쳐지며 바람 셰이더의 높이 기준이 사라졌다. 정적 표시를 끔. `WorldLit` 바람은 모델 높이 대신 월드 높이로 계산(줄인 모델도 제 키에 맞게 흔들림). **바람 머티리얼을 쓰는 오브젝트는 정적으로 표시하지 않는다.**

## 빌드 준비, 리스폰, 출구 빛 (2026-12-15)

- **디버그 정리**: 빌드에 보이던 시험용 큐브 `ResetProbe`를 씬·스크립트에서 삭제. `DebugKeys`·`PlayerDebugDisplay`는 정식 빌드에서 동작하지 않아 남김. 정식 빌드 성공 확인(143 MB, 결과물은 삭제).
- **낙하 리스폰**: 이 룸에서 밟아 본 제단과 현재 체크포인트 중 가까운 곳(`RunStats.ChooseFallRespawn`). 함수를 직접 불러 확인, 실제로 떨어져 보지는 않음.
- **최종 결과**: `S1`~`S3` → `Stage 1`~`Stage 3` (입장 배너와 같게).
- **장식**: 2D에서 제단 4곳·버튼 3곳을 가리던 풀·꽃·돌 삭제. 지형을 다시 만들면(`TerrainChunk`) `Decorations` 쪽은 다시 생길 수 있음.
- **룸 출구 빛**: 2D·3D 모두 높이 3.2 m, 안쪽 4 m까지 점점 옅게(3D는 연한 빛 덩어리 `Volume3D`). 빛 커튼·판정의 Z 폭을 그 출구의 땅 폭에 맞춤(처음엔 모두 6 m였는데 좁은 길에선 허공까지 나가고 S3-3 위 턱에선 모자라 떨어짐), 2D에서는 화면 끝에 노란 도트 점으로 보임(반투명 빛은 2D 팔레트 처리에서 배경색으로 바뀌어 안 보였음). 안개에 덮이지 않게 렌더 큐 3100.
- 남은 일: 빌드가 바꾼 설정 파일(`Assets/Settings`, `ProjectSettings`) 정리, 안 쓰는 AI 추론 패키지 셰이더 확인.
- **허브 남쪽 문** `M_DoorSouth`: Z 6 → 2 m(앞면 위치 그대로). 블록을 안 밀고 옆으로 뛰어 돌아갈 수 있게 됨(S2를 깨기 전에는 진행 잠금이 막음).
- **잠긴 입구 안내**: 자물쇠 3개 자식 `Notice`(`LockedEntranceNotice`, Interaction 트리거). 앞에 서면 "스테이지 N 잠김 / … 클리어 후 열립니다". 잠금은 `RoomExit.requiredCleared` 하나뿐.
- **제품 이름**: `2026_GameProgramingProject` → `Owlet's View`(저장 기록 위치도 새로 시작). 정식 빌드 `Builds/Windows/OwletsView.exe`(143 MB) 성공, 시작 오류 없음. 빌드본으로 처음부터 끝까지 플레이는 아직.
- **제출 준비 (12-15)**: `README.md` 추가(실행·조작, Owlet 그림 준비 방법). `Assets/ThirdParty`가 통째로 git 제외라 다른 PC에서 그림을 받아 넣어도 GUID가 달라 연결되지 않던 것 → 쓰는 Owlet 시트 4장의 `.meta`만 커밋(그림 원본은 제외). 새로 받은 저장소로 열어 보는 확인은 아직 안 함.
