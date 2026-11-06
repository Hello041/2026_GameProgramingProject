# 11주차 진행 상황 (2026-11-06 작성)

기준 문서: `Docs/prompts/week11.md`, `Docs/spec.md` 2.2·2.3·3.3·3.5·3.7·5.1

## 상태 요약
| 단계 | 내용 | 상태 |
| :--- | :--- | :--- |
| A | 룸·체크포인트·낙하 리스폰·룸 다시 시작, 3D 리셋 연출(피드백) | 완료, 사용자 플레이 확인 통과(2026-11-06). 커밋 `d23581e` |
| B | 일시정지 (`Paused`, 메뉴) | 완료, 사용자 UI 배치·플레이 확인 통과(2026-11-06). 커밋 완료 |

## 구조 한눈에 보기
- **현재 룸**: `RunStats.CurrentRoom`. `rooms` 인스펙터 목록에서 순서가 가장 앞인 룸이 시작 룸. `EnterRoom`은 더 뒤 순서일 때만 바꾼다
- **낙하 높이**: `RunStats.FallHeight` = 현재 룸과 앞 순서 룸들의 최솟값. 현재 룸이 바뀔 때 다시 계산
- **체크포인트 통과**: `PlayerInteractionSensor.Scan` → `Checkpoint.Pass()` → `RunStats.EnterRoom`. 접지 여부를 보지 않음
- **낙하**: `PlayerController.FixedUpdate`(kinematic이 아닐 때 = `Playing`이고 전환 중 아님)에서 판정 → `GameRoot.HandleFall` → 횟수 +1, `RespawnToCheckpoint(false)`
- **룸 다시 시작**: `GameRoot.Update`에서 `RoomReset` 액션 performed + `CanRoomReset` → `RespawnToCheckpoint(true)`
- **3D 리셋 연출**: 3D에서 전환 중이 아닐 때의 낙하·룸 다시 시작은 `GameRoot.ResetUnderCover`로 처리. 격자 채우기(0.3초, 입력 차단) → 다 덮인 순간 `ResetAll` → 이어서 풀어내기(1.0초에 입력 복귀). 2D의 리셋과 전체 재시작은 즉시. 전환 횟수에 들어가지 않도록 `OnResetCoverStarted`·`OnResetReleaseStarted` 이벤트를 따로 둠. 덮는 중 전체 재시작이 들어오면 예약된 리셋을 취소
- **퍼즐 리셋 범위**: 스위치·이동 오브젝트·블록이 `GameRoot.ShouldResetPuzzle(room, scope)`로 판단. `Respawn`은 그대로, `Room`은 현재 룸 소속만, `Full`은 전부
- **안전 구역**: `PushableBlock.TryMove` → `RunStats.IsInCheckpointSafeZone` → 모든 `Checkpoint.OverlapsSafeZone`. Z는 보지 않음. 면이 닿기만 한 위치는 겹침이 아님
- **일시정지**: `GameRoot.Update`에서 `Pause` 액션(ESC)이 눌리면 `Playing` → `Paused`, 그 밖에는 `ResumeGame`(`Paused`일 때만 동작). `Time.timeScale`은 `SetState` 한 곳에서 정하므로 어떤 상태로 나가도 1로 돌아옴. 연출 코루틴은 모두 `deltaTime`·`WaitForSeconds`라 수정 없이 멈췄다 이어짐
- **일시정지 중 플레이어**: 입력을 읽지 않음. kinematic으로 얼리지 않음(얼리면 속도를 잃어 점프가 끊김)
- **메뉴 [룸 다시 시작]**: `RestartRoom`. `Playing`으로 돌린 뒤 `RespawnToCheckpoint(true)`. 전환·리셋 연출 중이면 즉시 리셋해 연출을 끊고, 3D에서 연출이 없을 때는 3D 리셋 연출을 재생
- **HUD**: 일시정지 중에도 보임(패널 뒤). 게이지는 `CanRoomReset`이 false라 꺼짐
- **게이지**: `RoomResetGauge`가 액션 phase가 `Started`이고 `CanRoomReset`일 때만 이미지를 켜고 `GetTimeoutCompletionPercentage()`로 채움

## 스크립트
| 파일 | 내용 |
| :--- | :--- |
| `Scripts/Core/Room.cs` (새로) | 순서, 체크포인트, 낙하 높이 |
| `Scripts/Core/Checkpoint.cs` (새로) | 통과 처리, 안전 구역 판정, 기즈모(초록 = 트리거·리스폰 위치, 노랑 = 안전 구역) |
| `Scripts/UI/RoomResetGauge.cs` (새로) | `R` 원형 게이지 |
| `Scripts/UI/StatePanelSwitcher.cs` | (B) `pausePanel` 추가, 일시정지 중 HUD 유지 |
| `Scripts/Core/GameRoot.cs` | `runStats`·`dimensionMode`·`roomResetAction` 참조, `Stats`, `CanRoomReset`, `HandleFall`, `RespawnToCheckpoint`, `ResetUnderCover`, `ShouldResetPuzzle`. (B) `Paused`, `pauseAction`, `ResumeGame`, `RestartRoom`, `timeScale` |
| `Scripts/Dimension/DimensionMode.cs` | 리셋 연출 시작 함수·이벤트, `ResetCoverTime` |
| `Scripts/FX/DimensionFX.cs` | 리셋 연출 재생(`Play`에 시작 시간 인자 추가) |
| `Scripts/Core/RunStats.cs` | `rooms`, `CurrentRoom`, `FallHeight`, `EnterRoom`, `IsInCheckpointSafeZone`, `Full`에서 시작 룸으로 |
| `Scripts/Player/PlayerController.cs` | 낙하 판정, 리셋 위치(`Full` = 시작 위치, 나머지 = 현재 룸 체크포인트), 리셋 연출 중 고정. (B) 일시정지 중 입력 무시, `UpdateFrozen`에서 `Paused` 제외 |
| `Scripts/Player/PlayerInteractionSensor.cs` | 체크포인트 통과 호출 |
| `Scripts/Puzzle/PuzzleSwitch.cs`, `TriggeredMover.cs`, `PushableBlock.cs` | 룸 소속(`GetComponentInParent<Room>`, 없으면 경고), 리셋 범위 판정. 블록은 안전 구역 검사 추가 |
| `Scripts/Debug/PlayerDebugDisplay.cs` | 현재 룸·낙하 높이·낙하 횟수 표시 (HUD에 룸 표시가 없어 확인용으로 추가) |

## 룸 표 (사용자 확인 후 적용)
Y는 바닥 윗면 0 + 1. 낙하 높이는 모두 −10.

| 순서 | 룸 | 체크포인트 | 안전 구역 X | 퍼즐 오브젝트 | 고정 오브젝트 |
| :---: | :--- | :--- | :--- | :--- | :--- |
| 1 | `Room_S1` | (0, 1, 0) | −1.5~1.5 | | `Floor_Z0_Start`, `Floor_Z+4`, `Floor_Z-4`, `Connector_Z0_Z4`, `Wall_Z-4`, `Ledge_Z-4`, `Ladder_Z-4`, `Altar_Entry_Z0` |
| 2 | `Room_S2` | (8, 1, +4) | 6.5~9.5 | | `Floor_Z+4_Bridge`, `Altar_Exit_Z+4` |
| 3 | `Room_S3` | (16, 1, 0) | 14.5~17.5 | | `Floor_Z0_A`, `_B`, `_Step`, `_High`, `_Mid`, `_MidFar`, `_End`, `Ladder` |
| 4 | `Room_P1` | (70, 1, 0) | 68.5~71.5 | `Wall_P1`, `Switch_P1` | `Floor_P1_Z0`, `Floor_P1_Z-4`, `Altar_P1` |
| 5 | `Room_P2` | (84, 1, −4) | 82.5~85.5 | `Plat_P2`, `Switch_P2` | `Floor_P2_Z-4`, `Altar_P2` |
| 6 | `Room_P3` | (103, 1, 0) | 101.5~104.5 | `Lift_P3`(자식 `Switch_P3`) | `Floor_P_Base`(P3~P5 공용), `Floor_P3_High` |
| 7 | `Room_P4` | (120, 1, 0) | 118.5~121.5 | `Door_P4`, `Switch_P4` | `Floor_P4_Z+4` |
| 8 | `Room_P5` | (134, 1, 0) | 132.5~135.5 | `Slider_P5`, `Switch_P5` | |
| 9 | `Room_B1` | (154, 1, 0) | 152.5~155.5 | `Block_B1` | `Floor_B_Z0`(B 공용), `Floor_B1_Z-4`, `Ledge_B1`, `Altar_B` |
| 10 | `Room_B2` | (172, 1, 0) | 170.5~173.5 | `Block_B2` | `Connector_B2`, `Floor_B2_Z+4` |
| 11 | `Room_B3` | (178.5, 1, 0) | 177~180 | `Block_B3`, `Gate_B4`, `Switch_B4` | `Floor_B3_Z+4`, `Altar_B3`, `ExitPortal` |

- `Background`, `StartMarker`는 `Greybox` 바로 아래에 그대로 둠

## 에디터 작업
### MCP
- `Prefabs/Checkpoint.prefab`: Interaction 레이어, BoxCollider 트리거 (1, 20, 40) center y 9, `Checkpoint`(trigger = 자기 자신), 렌더러 없음
- `Greybox` 아래 `Room_*` 11개(원점, 스케일 1, `Room`), 표대로 오브젝트 이동(월드 위치 유지 확인), 체크포인트 11개 배치
- `Room.order`·`checkpoint`·`fallHeight`, `RunStats.rooms`, `GameRoot.runStats`·`dimensionMode` 연결
- 씬 저장 후 파일에서 값 확인

### 사람 (완료)
- `GameRoot.roomResetAction` ← `GameInput > Player/RoomReset`
- `HudPanel` 아래 `RoomResetGauge` 이미지 배치·연결

### 사람 (B단계, 완료)
- `GameRoot.pauseAction` ← `GameInput > Player/Pause`
- `Canvas/PausePanel`(배경 + `ResumeGameButton`·`RestartRoomButton`·`ReturnToTitleButton`) 배치, `OnClick` 연결
- `StatePanelSwitcher.pausePanel` ← `PausePanel`

## B단계 확인 결과 (MCP, 플레이 모드)
`pauseAction`·`pausePanel`은 플레이 중 메모리에만 임시로 넣었다. **ESC 키 입력과 실제 버튼 클릭은 시험하지 못했다**(Unity 창에 포커스가 없으면 키보드 입력이 막힘). ESC 분기와 같은 호출을 직접 실행했다.

| 항목 | 결과 |
| :--- | :--- |
| Ready·Result에서 ESC 분기 | 상태 그대로, `timeScale` 1 |
| 점프 중 일시정지 | `timeScale` 0, 위치·타이머 정지, 속도 7.5 유지. 재개 후 6.5로 비행 이어짐 |
| 전환 연출 중 일시정지 | 0.5초 동안 파동·카메라 값 그대로. 재개 후 전환 완료(3D, 도트 1 px) |
| 전환 연출 중 [룸 다시 시작] | 즉시 2D, 전환 끝남, 도트 6 px, 다음 프레임에 2D 카메라 |
| 낙하 리셋 연출 중 [룸 다시 시작] | 즉시 2D, 낙하 1회 유지, 예약된 리셋 남지 않음 |
| 3D(연출 없음)에서 [룸 다시 시작] | 3D 리셋 연출 재생, 1.0초 안에 입력 복귀 |
| 일시정지에서 전체 재시작 | `Playing`, `timeScale` 1, 패널 꺼짐, 기록 0 |
| 일시정지에서 [메인으로] | `Ready`, `timeScale` 1, 패널 꺼짐, 기록 0 |

## 확인 결과 (A단계, MCP, 플레이 모드)
함수를 직접 호출하거나 플레이어를 순간이동해 확인했다. `roomResetAction`은 플레이 중 메모리에만 임시로 넣었다.

| 항목 | 결과 |
| :--- | :--- |
| 체크포인트 통과 → 현재 룸 변경 | `Room_S1` → `Room_S3` |
| 이전 룸으로 이동 | `Room_S3` 유지, 낙하 아님 |
| 이전 순서 룸의 `EnterRoom` | 무시됨 |
| 낙하 | 현재 룸 체크포인트로 복귀, 횟수 +1, 블록 그대로 |
| `R` 길게 (가상 키 입력) | `Block_B2`만 원위치, 이전 룸 `Block_B1` 유지, 낙하 횟수 그대로 |
| 낙하 높이 최솟값 | 현재 룸 −3, 앞 룸 −10 → −10 (임시 값으로 확인) |
| 안전 구역 | `Block_B2` 176→175 가능, 175→174 불가, 176→177 불가. `Block_B3` 182→181 가능, 181→180 불가 |
| 전환 중 | `CanRoomReset` false |
| 전환 중 리스폰 포함 10회 반복 | 2D 복귀, 전환 중단, 오류 로그 없음 |
| 전체 재시작 | `Room_S1`, 기록 0, 시작 위치, 블록 3개 원위치 |


3D 리셋 연출 (피드백 반영 후, 연결된 씬에서 측정)

| 항목 | 결과 |
| :--- | :--- |
| 3D 낙하 | 시작에 낙하 +1, 0.305초에 2D·체크포인트로 이동(화면이 격자로 덮인 상태), 0.70초에 풀어내기 시작, 끝난 뒤 도트 6 px, 전환 횟수 변화 없음 |
| 3D 룸 다시 시작 | 0.307초에 2D, 1.012초에 입력 복귀, 그동안 `CanRoomReset` false, 낙하·전환 횟수 변화 없음 |
| 2D 룸 다시 시작 | 즉시 처리, 다른 룸 블록 유지 |
| 덮는 중 전체 재시작 | 즉시 2D·기록 0, 0.6초 뒤에도 예약된 리셋이 실행되지 않음 |

- 사용자 플레이 확인 완료: 실제 조작 전반과 3D 리셋 연출. 아래 알려진 제약의 B2·B3 경계 외 문제 없음

## 플레이 피드백 반영
| 피드백 | 반영 |
| :--- | :--- |
| `Space`를 누르고 있으면 점프가 계속되게 | 누른 채 착지하면 다시 점프(`PlayerController.Update`). 사다리에서는 눌렀을 때만 뛰어내림. 가상 입력으로 약 0.73초 간격 연속 점프와 뗀 뒤 멈춤 확인. 명세 1장 조작표·2.1-7·2.3·3.2, `CLAUDE.md` 8절 반영. 미커밋 |
| 버튼 이름은 처음으로보다 메인으로가 자연스러움 | 문서의 버튼 이름을 [메인으로]로 변경(명세, 5·11주차 프롬프트와 진행 기록). 함수·오브젝트 이름 `ReturnToTitle`은 유지 |
| 3D에서 리셋될 때도 화면 전환 연출을 넣는 게 낫겠음 | 낙하·`R` 모두, 격자로 덮은 뒤 이동하는 방식으로 구현 (사용자 선택). 2D 리셋·전체 재시작은 즉시 유지 |

## 명세 수정 (사용자 요청으로 반영함)
- **2.2 낙하 리스폰** "카메라와 차원 상태는 2D 직교 뷰로 즉시 복귀하고" → "2D에서는 즉시, 3D에서는 도트 격자가 화면을 덮은 순간(0.3초) 2D 직교 뷰로 복귀해 풀어내기까지 전환과 같은 1.0초 연출을 재생하고(전환 횟수에 세지 않음)"
- **3.5 검증 기준** 끝에 추가: "3D에서의 낙하 리스폰·룸 다시 시작은 격자가 화면을 덮은 프레임에 이 일괄 호출을 한다."
- **5.1 #7** "2D로 즉시 복귀" → "격자 연출과 함께 2D로 복귀"
- **3.7 낙하 리스폰·룸 다시 시작·재시작**: 2D·전체 재시작은 전환 연출 없이 바로 적용, 3D의 낙하·룸 다시 시작은 1.0초 연출로 구분
- **5.1 #9** "2D로 복귀" → "격자 연출과 함께 2D로 복귀"

## 정리 (동작 변경 없음, 미커밋)
- 리셋 연출에도 쓰이게 되어 이름 변경: `DimensionMode.IsSwitching` → `IsTransitioning`, `OnSwitchEnded` → `OnTransitionEnded`, 내부 코루틴 변수와 `PlayerController`의 필드·핸들러도 같은 이름으로. `OnSwitchStarted`, `RequestSwitch`는 실제 차원 전환만 뜻하므로 유지
- `PlayerController` 주석의 `S`, `A/D`를 방향키로 수정. `DimensionShadows`의 평면 셰이딩 TODO를 12주차로 변경

## 명세·프롬프트와 다르게 한 부분
- (B) 3D에서 연출이 없을 때 메뉴 [룸 다시 시작]은 즉시가 아니라 3D 리셋 연출을 재생(명세 3.7). 전환·리셋 연출 중에는 즉시
- (피드백) 3D에서의 낙하·룸 다시 시작은 즉시가 아니라 1.0초 연출 (프롬프트 A-3 "세 단계 모두 2D로 즉시", 명세 2.2·5.1 #7). 리셋 자체는 0.3초 늦게 일어나고, 낙하 횟수는 판정 순간에 올림
- 체크포인트 트리거(X 1 m, 높이 20 m)와 안전 구역(±1.5 m, 높이 2.5 m)을 분리함. 높은 발판에서 뛰어내릴 때 지나치지 않게 하려는 것으로, 룸 표 확인 때 함께 승인받음
- `RunStats`에 씬의 룸 목록을 인스펙터로 둠. 시작 룸·낙하 높이 최솟값·안전 구역 검사에 씀. 룸을 추가하면 이 목록에도 넣어야 함
- 안전 구역 바닥을 "리스폰 위치 − 1 m"(`heightAboveFloor`)로 정함. 명세에 기준 높이가 없어 임의로 정함
- `PlayerDebugDisplay`에 현재 룸 표시 추가 (프롬프트에 없음)

## 알려진 제약
- 일시정지 중에 `R`을 누르기 시작해 누른 채 재개하면, 재개 후 0.5초가 찼을 때 룸 다시 시작이 실행될 수 있음
- `Block_B2`를 오른쪽에서 밀다가 x 178 부근의 `Room_B3` 체크포인트를 밟으면 현재 룸이 넘어가, `R`로 `Block_B2`가 돌아오지 않음. 룸을 합치는 해결안이 있으나 프로토타입이라 사용자 결정으로 그대로 둠. 12주차 데모 룸에서는 퍼즐 동선과 다음 룸 체크포인트가 겹치지 않게 배치할 것
- 모든 룸의 가장 낮은 바닥이 y 0이라 낙하 높이가 전부 −10. "이전 룸 바닥에 서 있어도 낙하 아님"은 지금 배치에서 항상 통과하므로, 최솟값 계산은 임시 값으로 따로 확인함
- `Room_S3`는 약 56 m로 화면 약 2.6개 크기 (퍼즐 없는 이동 테스트 구간이라 나누지 않음)
- `R`을 전환 연출이 끝나기 직전에 누르기 시작해 끝난 뒤 0.5초가 차면 실행됨(연출 중 완료된 경우만 무시)
- `Block_B3`를 −X로 밀 수 있는 끝이 x 180에서 x 181로 바뀜 (안전 구역). 제단 겹침 테스트 위치 x 181은 유지

## 남은 일
