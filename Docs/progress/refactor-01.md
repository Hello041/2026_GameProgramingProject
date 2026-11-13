# 리팩토링 1차 진행 상황 (2026-11-13 작성, 완료)

기준 문서: `Docs/prompts/refactor-01.md`. 브랜치 `refactor/player` (커밋·main 합치기는 사용자가 플레이 확인 뒤)

## 상태 요약
| 항목 | 상태 |
| :--- | :--- |
| `PlayerController` 나누기 → `PlayerBody`·`PlayerGrab` | 코드 완료, 컴파일 오류·경고 없음 |
| 버그 1: 막혀 있는 동안 시작한 `R` 누르기 | 코드 완료 |
| 버그 2: 사다리 아래 `Space` 누른 채 `↑` | 코드 완료 |
| `Player.prefab` 연결 | 완료 (`PlayerGrab.grabAction`은 사용자가 연결. MCP가 Input Action 하위 에셋을 못 넣음) |
| 플레이 확인 | 사용자 확인 통과 (2026-11-13) |

## 나눈 구조
| 클래스 | 맡는 일 |
| :--- | :--- |
| `PlayerController` (487 → 약 370줄) | 입력, 이동·점프·중력, 사다리, 제단 전환 요청, 낙하 판정, 운반(`Carry`·`CanBePushed`), 전환·상태 고정, 리셋. 다른 스크립트가 쓰는 공개 멤버는 모두 그대로 |
| `PlayerBody` (새로) | 3D·2D 몸 콜라이더 켜기·끄기(`SetBody`), `ConstraintsFor`, 접지(`FindGround`), 3D→2D 겹침(`CanSwitchTo2D`), 몸 둘레 블록 찾기(`FindBlock`), 밀려도 되는지(`CanMove`, 이전 `CanBePushed`의 SweepTest) |
| `PlayerGrab` (새로) | F 입력(`ReadInput`), 잡기 갱신(`UpdateGrab`), 놓기(`Release`), 밀기 판단과 면 정면으로 끌어당기는 수평 속도(`Pull`) |

- 새 컴포넌트는 `Update`·`FixedUpdate`를 돌리지 않고 `PlayerController`가 순서대로 부른다. `FixedUpdate` 순서는 그대로
- 속도·중력 적용은 `PlayerController`에 남김(`GrabMove`가 `grab.Pull` 결과에 `ApplyGravity`)
- `IsGrounded`·`GroundCollider`는 따로 유지(고정될 때 `GroundCollider`만 비우는 기존 동작 때문)
- `PlayerGrab.Release()`가 `grabHeld`도 지움. 이전에는 고정될 때 지우지 않았지만, 고정 중에는 `Update`가 매 프레임 거짓으로 덮으므로 동작 차이 없음

## 버그 수정
1. `GameRoot`: `R`을 누르기 시작한 프레임에 받을 수 있는 상태였는지(`roomResetPressAccepted`)를 기억하고 `CanRoomReset`에 포함. 게이지는 원래 `CanRoomReset`을 보므로 수정 없이 그 누르기에 차지 않음
2. `PlayerController`: 오르기를 시작하는 순간 `jumpPressedTime`을 지움

## 에디터 작업
### MCP
- `Player.prefab`에 `PlayerBody`·`PlayerGrab` 추가
- `PlayerBody`: config, rb, body(3D CapsuleCollider), body2D(Body2D BoxCollider), groundMask = World
- `PlayerGrab`: config, player, playerBody
- `PlayerController`: playerBody, grab
- 프리팹 저장 후 파일에 값 남은 것 확인. 씬의 Player 인스턴스 오버라이드는 건드리지 않음(씬에 옮긴 필드 오버라이드 없음)

### 사람이 한 작업
- `Player.prefab`의 `PlayerGrab.grabAction`에 `Player/Grab` 연결

## 남은 일
- 커밋·main 합치기
