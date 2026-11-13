# 리팩토링 1차 프롬프트: PlayerController 나누기 + 버그 2개

`CLAUDE.md`를 먼저 읽고 작업해 줘. 5~11주차 결과물이 있다고 가정한다(`Docs/progress/week11.md` 참고). 명세(`Docs/spec.md`)의 동작은 바꾸지 않는다.

## 목표

1. **동작 변화 없이** `PlayerController.cs`(약 490줄)를 역할별로 나눠 읽고 고치기 쉽게 만든다.
2. 아래 "고칠 버그" 2개만 동작을 바꾼다.
3. 다른 스크립트(`GameRoot` 등)는 버그 수정에 필요한 만큼만 고친다.

## 진행 방식

- **작업 전에 git 브랜치를 만든다.**
  1. `git status`로 커밋하지 않은 변경이 없는지 확인한다. `Fonts/NotoSansKR-Regular SDF.asset` 외의 변경이 남아 있으면 브랜치를 만들지 말고 멈춰서 알려 준다(내가 먼저 커밋한다).
  2. 현재 브랜치(보통 `main`)에서 `git switch -c refactor/player`로 새 브랜치를 만들고 그 브랜치에서 작업한다. 같은 이름의 브랜치가 이미 있으면 멈춰서 알려 준다.
  3. 브랜치를 만드는 것 외의 git 명령(`commit`, `merge`, `reset`, `checkout -- 파일`, `restore`, `push` 등)은 쓰지 않는다. 커밋과 main에 합치는 것은 내가 플레이로 확인한 뒤 직접 한다.
- **먼저 나눌 계획(클래스별로 옮길 필드·메서드, 인스펙터에서 다시 연결해야 할 참조)을 보여 주고 내 확인을 받은 뒤** 진행해 줘.
- 끝나면 `CLAUDE.md` 7절 형식으로 보고하고, 진행 기록은 `Docs/progress/refactor-01.md`에 남겨 줘.

## 나누는 방향

`PlayerController`가 지금 하는 일: 입력 읽기, 제단 전환 요청, 낙하 판정, 승강 발판 운반, 이동·점프, 블록 잡기·밀기, 사다리, 접지 판정, 3D→2D 겹침 검사, 몸(콜라이더) 전환, 전환·상태에 따른 고정, 리셋.

아래처럼 **세 덩어리**로 나누는 것을 기본안으로 한다. 더 나은 경계가 있으면 계획 단계에서 제안해 줘. 파일을 잘게 쪼개는 것이 목표가 아니므로 세 개를 넘기지 않는다.

| 클래스 | 맡는 일 | 지금 코드에서 옮길 것 |
| :--- | :--- | :--- |
| `PlayerController` (유지) | 입력, 이동·점프·중력, 사다리, 제단 전환 요청, 낙하 판정, 운반(`Carry`·`CanBePushed`), 전환·상태 고정, 리셋 | 나머지 전부 |
| `PlayerBody` (새로) | 3D 몸·2D 몸 콜라이더와 그 모양을 쓰는 판정 | `body`, `body2D`, `groundMask`, `SetBody`, `ConstraintsFor`, `CheckGround`(접지·`GroundCollider`), `CanSwitchTo2D`, 블록 후보 찾기용 몸 둘레 조회 |
| `PlayerGrab` (새로) | 블록 잡기·놓기·밀기 | `grabAction`, `grabbedBlock`, `grabCandidate`, `grabDirection`, `grabHeld`, `UpdateGrab`, `FindGrabCandidate`, `ReleaseGrab`, `GrabMove` |

### 지켜야 할 것

- **다른 스크립트가 쓰는 공개 멤버는 `PlayerController`에 그대로 남긴다**(안에서 새 클래스로 넘겨도 됨): `Mode`, `IsGrounded`, `GroundCollider`, `IsClimbing`, `IsGrabbing`, `CanGrab`, `CanUseAltar`, `Position`, `Body`, `Velocity`, `LastJumpUsedCoyote`, `LastJumpUsedBuffer`, `Jumped`, `SwitchBlocked`, `RequestSwitch`, `Carry`, `CanBePushed`. 그래야 `PushableBlock`, `TriggeredMover`, `AltarHintText`, `PlayerDebugDisplay`, `DebugKeys` 등을 고치지 않아도 된다. 꼭 바꿔야 하면 계획에 적는다.
- `PlayerController` **클래스·파일 이름과 `.meta`는 바꾸지 않는다**(씬·프리팹 연결 유지).
- 새 클래스는 같은 Player 오브젝트에 붙는 컴포넌트로 하고, 서로의 참조는 인스펙터로 연결한다(`GetComponent`로 찾지 않음, CLAUDE.md 6절).
- 필드를 다른 컴포넌트로 옮기면 인스펙터 값이 사라진다. **옮긴 필드 목록과 다시 넣을 값**(예: `body`, `body2D`, `groundMask`, `grabAction`)을 보고하고, MCP로 `Player.prefab`에 연결한 뒤 프리팹·씬을 저장하고 **파일에 값이 남았는지 확인**한다. MCP로 안 되면 작업 목록으로 넘긴다.
- 같은 클래스 안에 남는 필드 이름을 바꿀 때는 `[FormerlySerializedAs]`를 붙인다. 되도록 이름을 바꾸지 않는다.
- 물리 처리 순서가 바뀌지 않게 한다. 지금 `FixedUpdate` 순서: 낙하 판정 → 지난 발판 속도 빼기 → 접지 판정 → 센서 조회 → 사다리 시작 → 잡기 갱신 → 잡기 이동 / 사다리 / 이동 → 발판 속도 더하기. 새 컴포넌트가 자기 `FixedUpdate`를 따로 돌리지 말고 `PlayerController.FixedUpdate`가 순서대로 호출한다.
- 씬 Player 인스턴스의 `dimensionMode`·`viewCamera` 오버라이드는 유지한다(Revert All 금지).

## 고칠 버그 (동작 변경)

**1. 막혀 있는 동안 시작한 `R` 누르기가 나중에 실행됨** (`GameRoot`)
- 지금: 일시정지 중에 `R`을 누르기 시작해 누른 채 재개하면, 재개 후 0.5초가 차는 순간 룸 다시 시작이 실행된다. 전환 연출이 끝나기 직전에 누르기 시작한 경우도 같다(진행 기록 "알려진 제약").
- 바꿀 동작: **`CanRoomReset`이 거짓인 동안 시작된 `R` 누르기는 무시**한다. 다시 떼고 눌러야 한다. 게이지도 그 누르기에는 차지 않는다.

**2. 사다리 아래에서 `Space`를 누른 채 `↑`를 누르면 바로 뛰어내림** (`PlayerController`)
- 원인: `Space`를 누르고 있으면 땅에 있는 동안 점프 입력 시간이 계속 갱신되는데, 그 상태로 오르기를 시작하면 `Climb()`가 그 입력을 "뛰어내리기"로 받는다.
- 바꿀 동작: **오르기를 시작하는 순간 남아 있던 점프 입력을 지운다.** 사다리에서는 지금처럼 새로 눌렀을 때만 뛰어내린다.

## 하지 않을 것

- 위 두 개 외의 동작 변경, 수치 변경
- `GameRoot`·`PlayerInteractionSensor`·`DimensionMode` 등 다른 스크립트 구조 변경 (다음 리팩토링에서 따로)
- 새 기능, 12주차 작업

## 확인 기준

리팩토링 뒤 아래가 **이전과 똑같이** 동작해야 한다. 코드상 확인한 것과 직접 플레이로 확인해야 할 것을 구분해 보고해 줘.
- 2D·3D 이동, 점프 높이·거리(디버그 표시 약 1.9 m / 3.6 m), 코요테·버퍼, `Space` 누르고 있으면 연속 점프
- 사다리 오르내리기, 꼭대기에서 걸어 나가기, `Space`로 뛰어내리기
- 2D 착시 접지(다른 깊이 발판), 3D→2D 겹침 거부, 제단 `E` 전환·Z 재배치, `Tab` 전환
- 블록 잡기·밀기(X·Z, 대각선 입력, 막힘·낭떠러지·안전 구역), 잡은 채 따라가기
- 승강 발판 탑승, 밀어내는 슬라이더(P5), 이동 오브젝트 대기
- 낙하 리스폰(2D 즉시 / 3D 격자 연출), `R` 룸 다시 시작, 일시정지, 전체 재시작
- 버그 1·2가 고쳐졌는지
- 콘솔 오류·경고 없음, `Player.prefab`·씬에 Missing 참조 없음
