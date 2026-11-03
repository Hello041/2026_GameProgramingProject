# 6주차 진행 상황 (2026-10-30 작성, 2026-11-02 완료)

기준 문서: `Docs/prompts/week06.md`, `Docs/spec.md` 2.1·2.3·3.1·3.2절

## 상태 요약
- **6주차 완료.** 완료 기준 11개 통과, 남은 일은 디버그 측정 버그 수정 커밋(사용자가 직접)과 7주차로 넘긴 원형 그림자뿐
- 스크립트·씬·에셋 구성 완료, 플레이 모드 시작 시 콘솔 오류 없음
- 플레이 피드백 반영: 3D 카메라 기준 이동, 사다리 좌우 이동·꼭대기 자동 보정 제거 (재테스트 완료)
- 완료 기준 11개 플레이 확인 통과 (`a005ba8`에 커밋됨)
- 점프 실측 높이 약 1.9 m / 수평 3.6 ~ 3.7 m (디버그 측정 버그 수정 후 재측정)
- Kenney 에셋 5종을 `Assets/Kenney/`에 추가하고 git에서 제외

## 완료

### 스크립트 (컴파일 오류·경고 없음)
| 파일 | 내용 |
| :--- | :--- |
| `Settings/GameInput.inputactions` | Player 맵: Move(WASD, Digital 모드), Jump(Space), Interact(E), RoomReset(R, Hold 0.5초), Pause(ESC). Interact·RoomReset·Pause는 정의만 |
| `Scripts/Dimension/DimensionTransitionConfig.cs` | 전환 타이밍 SO (총 0.7 / 보간 0.15~0.55 / 투영 0.35) |
| `Scripts/Dimension/DimensionMode.cs` | `Dimension`(Mode2D/Mode3D), `RequestSwitch(targetZ)`, `OnSwitchStarted(mode, z)`·`OnSwitchEnded`. 리셋 시 이벤트 없이 2D 복귀 |
| `Scripts/Player/PlayerMovementConfig.cs` | 이동 수치 SO. 상승 중력·점프 초속은 높이·시간에서 계산하는 읽기 전용 프로퍼티 |
| `Scripts/Player/PlayerController.cs` | 2D·3D 이동, 점프(코요테·버퍼), SphereCast 접지, 사다리, 전환·게임 상태에 따른 `isKinematic` 고정, 발밑 그림자 켜기·끄기, 리셋 |
| `Scripts/Player/PlayerInteractionSensor.cs` | 매 물리 프레임 `OverlapCapsuleNonAlloc`으로 Interaction 조회. 사다리 찾기, 포탈 닿으면 클리어. `TODO(7주차)` 2D 몸 모양 조회 |
| `Scripts/Puzzle/Ladder.cs` | 오르기 최고 높이(`climbTop`, 이전 이름 `topExit`) |
| `Scripts/Puzzle/ExitPortal.cs` | `Reach()` → `GameRoot.ClearGame()` |
| `Scripts/Camera/CameraPreset.cs` | 렌즈·회전·거리·오프셋·추적 시간·세로 데드존 SO |
| `Scripts/Camera/CameraController.cs` | `SmoothDamp` 추적(LateUpdate), 0.7초 전환 코루틴, 리셋 시 다음 LateUpdate에서 2D로 스냅 |
| `Scripts/Debug/DebugKeys.cs` (수정) | Tab = 현재 Z에서 전환 (Playing에서만, `TODO(14주차): 삭제`) |
| `Scripts/Debug/PlayerDebugDisplay.cs` | F3 토글, OnGUI로 모드·접지·사다리·속도·점프 실측 높이/수평 거리·코요테/버퍼 사용 표시 |

### MCP로 한 에디터 작업
- **패키지**: Visual Scripting(`com.unity.visualscripting`) 제거. 3D 템플릿 기본 패키지로, 안에 든 네임스페이스 없는 `PlayerController` 예제 클래스와 이름이 겹쳐 MCP가 컴포넌트를 찾지 못했음. 프로젝트에서 사용하는 곳 없음
- **설정 에셋** (`Settings/`)
  - `PlayerMovementConfig`, `DimensionTransitionConfig`: 기본값
  - `CameraPreset_2D`: 직교, size 6, 회전 0, 거리 20, 오프셋 (0,1,0)
  - `CameraPreset_3D`: 원근, FOV 35, 회전 (25,35,0), 거리 20, 오프셋 0
  - `PlayerFrictionless`: Combine Minimum
- **머티리얼** (`Materials/`): `M_World_Red`, `M_Ladder_Wood`, `M_Background_Blue`(Unlit), `M_Portal`, `M_FootShadow`(Decal)
- **URP**: `PC_Renderer`에 Decal Renderer Feature 추가 (현재 품질 레벨 PC)
- **그레이박스** (`Greybox/` 아래, 발판은 World 레이어·빨강, 윗면 y=0 기준)

| 이름 | 위치 | 스케일 | 용도 |
| :--- | :--- | :--- | :--- |
| Floor_Z0_Start | (0, -0.5, 0) | (20, 1, 2) | 시작 발판 |
| Floor_Z0_A | (17, -0.5, 0) | (8, 1, 2) | 3 m 틈 건너기 |
| Floor_Z0_Step | (25, 1, 0) | (8, 1, 2) | 1.5 m 단차 오르기 |
| Floor_Z0_StepLong | (32.5, 1, 0) | (7, 1, 2) | 단차 이어짐. x 36 오른쪽은 바닥 없는 구간 |
| Floor_Z0_High | (38, 5, 0) | (12, 1, 2) | 사다리 위 발판 (윗면 5.5) |
| Floor_Z0_End | (52, -0.5, 0) | (16, 1, 2) | 끝 발판 |
| Floor_Z+4 | (0, -0.5, 4) | (20, 1, 2) | Z +4 발판 |
| Connector_Z0_Z4 | (-7, -0.5, 2) | (2, 1, 2) | Z 0 ↔ +4 연결 발판 |
| Floor_Z-4 | (0, -0.5, -4) | (20, 1, 2) | Z -4 발판 (Z 0과 2 m 틈) |
| Floor_Z-4_Far | (20, -0.5, -4) | (10, 1, 2) | 5 m 틈 (못 건너야 함) |
| Block_Z-4_2.5m | (5, 1.25, -4) | (2, 2.5, 2) | 2.5 m 단차 (못 올라야 함) |

  - `Ladder` (31, 4, 0): Interaction 레이어, 트리거 (1.2, 5, 2), 자식 `Visual`(나무색 판, 콜라이더 없음)·`ClimbTop`(월드 (31, 6.4, 0), 위 발판에 섰을 때 중심 높이 6.3보다 0.1 위)
  - `ExitPortal` (58, 1, 0): Interaction 레이어, 트리거
  - `Background` (25, 3, 15): 콜라이더 없음, 파랑
  - `StartMarker` (0, 1, 0)
- **Player** (`Prefabs/Player.prefab`, 씬 인스턴스 연결)
  - (0, 1, 0), Player 레이어
  - Rigidbody: 중력 끔, Interpolate, Continuous, FreezeRotation
  - CapsuleCollider: 0.4 / 1.6, `PlayerFrictionless`
  - `PlayerInteractionSensor`: Interaction 마스크
  - `PlayerController`: config, rb, body, sensor, groundMask(World), footShadow 연결 (dimensionMode는 씬 인스턴스에서 연결)
  - 자식 `Visual`(캡슐 0.8배), `FootShadow`(Decal Projector, 로컬 (0, -0.8, 0), 회전 (90,0,0), 크기 0.8×0.8×10, 피벗 (0,0,5))
- **GameRoot**: `DimensionMode`(전환 설정), `PlayerDebugDisplay`(player) 추가, `DebugKeys`에 dimensionMode·player 연결
- **Main Camera**: `CameraController` 추가, 참조 6개 연결
- 씬 저장

### 사람이 한 에디터 작업
- `PlayerFrictionless` Dynamic·Static Friction 0
- `Player.prefab`의 Move/Jump에 `GameInput > Player/Move`, `Player/Jump` 연결
- 씬 Player 인스턴스: dimensionMode에 GameRoot 연결, 콜라이더 머티리얼을 에셋으로 교체 후 프리팹에 Apply, FootShadow Decal override Revert, FootShadow 로컬 y -0.8 프리팹에 Apply
- `ResetProbe`를 (-8, 3, 4)로 이동 (시작 위치에서 플레이어와 닿지 않게)

## 수정 이력

### 설정 오류 수정
- **콜라이더 머티리얼 복사본**: MCP로 콜라이더 속성을 읽어 확인하는 과정에서 `material`에 접근해, 씬 안에 `PlayerFrictionless (Instance)`(마찰 0.6)가 생겨 연결되어 있었음 → 에셋으로 교체, 복사본 제거
- **Decal override**: 씬 인스턴스의 Decal Projector가 기본값(1×1×1, URP 기본 머티리얼)으로 덮여 있었음 → Revert
- **씬 참조 유실**: MCP로 연결한 `CameraController`·`DimensionMode`·`PlayerDebugDisplay`·`DebugKeys` 참조가 저장된 씬 파일에서 비어 있어 시작 시 NullReference 발생 → 다시 연결, 저장 후 파일에서 값 확인. 원인은 확인하지 못함(같은 방식으로 연결한 Player 프리팹·Ladder 참조는 정상 저장됨)
- **발밑 그림자 위치**: 플레이어 중심에서 투영해 몸 아래쪽에도 그림자가 찍히던 것을 발끝(y -0.8)에서 투영하도록 변경
- **발밑 그림자 겹침**: 투영 깊이 10 m라 겹친 아래 발판에도 찍히던 것을, `FootShadow.cs`가 매 프레임 World 레이캐스트로 첫 표면을 찾아 데칼 상자를 발끝~표면 아래 0.5 m로 줄이도록 변경(표면이 없으면 숨김)

### 1차 플레이 피드백 반영
| 피드백 | 반영 |
| :--- | :--- |
| 3D에서 W/S·A/D가 화면 방향과 달라 헷갈림 | 1차: 카메라 Yaw 35° → 25° 시도 → 시야 문제가 아니라는 피드백으로 되돌림(35°). 2차: **카메라 기준 이동**으로 변경. 입력을 카메라 Yaw만큼 회전 (`PlayerController.viewCamera` = Main Camera, 씬 인스턴스에서 연결) |
| 사다리에서 좌우 이동 가능하게 | 오르는 중 A/D로 좌우 이동(사다리 속도), 트리거를 벗어나면 오르기 종료 |
| 사다리 꼭대기 자동 보정 없이 | `MovePosition` 올라서기 제거. 꼭대기(`climbTop` 높이)에서 멈추고 A/D로 옆 발판에 걸어 나감 |

- 명세 수정: `Docs/spec.md` 2.1-3·3.2(3D 이동을 카메라 기준으로), 2.1-7(사다리 조작), 3.4(사다리 꼭대기 처리)
- 영향: W만 눌러도 월드 X·Z가 함께 바뀌므로, Z 배치 줄 사이 이동이 비스듬해짐. 9주차 블록 밀기("입력이 더 큰 축으로 민다")는 카메라 기준 입력을 월드 축으로 판정하는 방식을 그때 정해야 함

## 에셋·저장소
- `Assets/Kenney/`: brick-kit, cube-pets, mini-forest, nature-kit, platformer-kit (총 약 108 MB)
- `.gitignore`에 `/[Aa]ssets/Kenney/`, `/[Aa]ssets/Kenney.meta` 추가
  - 주의: 씬·프리팹에 Kenney 에셋을 배치하면 참조만 커밋되고 에셋·`.meta`(GUID)는 저장소에 없음. 다른 PC에서는 Missing이 되므로, 쓰는 에셋만 `_Project/` 아래로 복사해 커밋하거나 폴더를 따로 백업해야 함
- 아트 테마 선택(명세 6장, Kenney Platformer Kit / 브릭 키트)은 미정. 에셋 기반 레벨 배치는 7주차 착시 판정 확인 뒤 진행 예정
- `Fonts/NotoSansKR-Regular SDF.asset`은 TMP **Dynamic** 모드(`Clear Dynamic Data On Build` 켜짐)라, 플레이하면 화면에 나온 글자가 채워지고 빌드·Clear 때 비워지면서 수천 줄짜리 변경이 반복해서 생김
  - 게임 동작에는 영향 없음(글자는 실행 중에 다시 만듦). 의미 없는 변경이므로 커밋에서 빼고 `git restore`로 되돌림
  - 한글 문구가 거의 정해지는 UI 작업 시점(11~13주차)에 쓰는 글자를 미리 굽는 Static 모드 전환 검토

## 다음 주차로 넘어가는 것 (Z축 관련, 미구현)
| 기능 | 예정 |
| :--- | :--- |
| 2D용 플레이어 몸(착시 판정), 2D 접지·트리거 조회 | 7~8주차 |
| 제단 전환과 Z 재배치 (`RequestSwitch(targetZ)`와 플레이어 Z 이동은 준비됨) | 7~8주차 |
| `TriggeredMover`(Z 이동 발판·방해물), 밀 수 있는 블록 | 9~10주차 |

- 지금 2D에서는 플레이어와 같은 Z의 발판하고만 부딪힘 (다른 Z 발판은 통과). 7주차 2D 몸 추가로 해결
  - 그래서 Z -4에 있는 5 m 틈·2.5 m 단차는 Tab으로 3D 전환 → Z -4로 이동 → Tab으로 2D 복귀(현재 Z 유지) 후 2D에서 테스트함. 3D에서는 카메라 기준 이동이라 D만 누르면 비스듬히 뛰어 X 거리가 짧게 나옴
- 7주차 확인 필요: 2D 몸이 발판 이음새·모서리에 걸리지 않는지, 2D 접지 판정이 안정적인지(명세 3.3 "검증과 대안"). 문제가 있으면 오브젝트마다 2D용 콜라이더를 붙이는 방식으로 바뀌므로 가장 먼저 확인
- 그레이박스는 테스트용. 나중에 바꿔도 코드 수정 없음 (지킬 규칙: World 레이어 BoxCollider·Z 두께 2 m·Z 4의 배수, 사다리 `ClimbTop` = 위 발판 윗면 + 0.9, 포탈 Interaction 트리거, 씬의 Player 위치 = 시작·리셋 위치)

## 플레이 테스트 결과
- 완료 기준 11개 전부 통과, 3D 카메라 기준 이동 재테스트 통과, 디버그 표시 한글 정상
- 점프 실측: 높이 약 1.9 m / 수평 3.6 ~ 3.7 m (기준 1.9 ~ 2.1 m / 약 3.6 m 충족. 높이가 1.9 근처인 것은 물리 계산 간격 0.02초 때문)

### 디버그 측정 버그 수정 (`PlayerDebugDisplay.cs`)
- 증상: 실측이 높이 0.19 m / 수평 0.10 m로 표시됨 = 물리 1프레임(0.02초) 이동량
- 원인: 점프 다음 물리 프레임에 `PlayerDebugDisplay.FixedUpdate`가 `PlayerController.FixedUpdate`보다 먼저 실행되면, 점프 전 `IsGrounded = true`가 남아 있어 측정이 바로 끝남
- 수정: 공중 상태를 한 번 확인한 뒤에만 착지로 측정 종료. 이동 코드는 변경 없음

## 남은 일
1. `PlayerDebugDisplay.cs`·`Docs/progress/week06.md` 커밋 (사용자가 직접. 폰트 에셋은 제외)
2. 원형 그림자 텍스처 (지금은 네모난 데칼) → 7주차 작업 중에 넣음

## 명세와 다르게 한 부분
- 2D 카메라 Z를 `플레이어 Z − 20`으로 계산 (명세는 −20 고정). 시작 Z 0에서는 같고, 직교 투영이라 화면 차이 없음
- 사다리에 하단 위치 정보를 두지 않음. 바닥에서 S를 누르면 접지 판정으로 오르기 종료. 아래 방향은 공중에서만 사다리에 붙음(위 발판에서 S로 붙지 않게)
- 사다리에서 Space는 일반 점프 초속으로 뛰어내림
- 명세에 없는 값을 임의로 정함: 사다리 속도 3 m/s(상하·좌우 공통), 접지 감속 60 m/s², 카메라 추적 시간 0.15초 (모두 SO에서 조정 가능)
- 디버그 표시는 OnGUI 사용 (씬에 UI 오브젝트를 만들지 않음)
- Tab 전환은 Playing 상태에서만 동작
- 사다리 좌우 이동·꼭대기 처리는 프롬프트(`week06.md` 5절)와 다름 → 사용자 피드백으로 변경, 명세는 수정함
