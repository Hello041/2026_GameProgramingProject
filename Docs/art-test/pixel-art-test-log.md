# 픽셀 아트 비교 시험 기록 (브랜치 `art-test/pixel`)

12주차 C단계(아트 적용) 전에, Kenney 로우폴리 대신 픽셀 타일셋·스프라이트를 쓰면 어떤지 R2·R3에서 시험한 기록이다. 시험용이라 `Assets/ThirdParty/` 원본을 직접 참조한다(git 제외 폴더라 다른 PC에서는 Missing). 명세(3.6·3.7)와 다른 부분은 맨 아래에 모았다.

## 단계별 진행

### 0. Swamp 타일셋 (이전 작업)
- `Game/WorldLit`에 `_WorldTile` 토글(`_WORLD_TILE`)과 `_TopEdgeMap` 추가: 월드 좌표 UV, 옆면 맨 윗줄 1 m는 윗면 타일, 나머지·윗면은 채움 타일.
- 머티리얼 `Materials/ArtTest_Pixel/`. 소품(나무·바위·덤불·사다리)과 배경은 URP Unlit 컷아웃 판.
- `CameraPreset_2D.pixelSize` 6 → 3.
- 문제: 1080p에서 2D 도트와 타일 해상도(32 px/m)가 안 맞아 텍셀이 빠짐, 배경이 밝고 커서 발판과 경쟁, 벽·바닥 경계가 안 보임, 3D에서 배경 판 아래가 비고 장식 판이 뜸.

### 1. Nature 타일로 교체
- 기준 1 m = 16 px. `Nature/PNG/Tiles/tile43.png`(48×48) 한 장에서 16 px 줄 두 개만 씀.
  - 윗면 띠: 맨 윗줄(풀). `_TopEdgeMap` Tiling (1, 1/3), Offset (0, 2/3)
  - 채움: 둘째 줄(갈색 흙 + 돌). `_BaseMap` Tiling (1, 1/3), Offset (0, 1/3)
  - 48×16 px 띠 = 3 m × 1 m 반복. 셋째 줄(남색 바탕)은 안 씀.
  - 43번을 고른 이유: 후보(22·27·43·49·72)를 이어 붙여 보니 43번만 가로·세로 이음새가 없었음.
- `WorldLit`: 월드 타일일 때 Tiling·Offset = 텍스처에서 잘라 쓸 영역, `_PixelsPerMeter`(16)로 반복 크기 결정. 영역 경계에서 밉맵이 튀지 않게 LOD 0으로 읽음.
- 텍스처 가져오기: Point, 압축 없음, 밉맵 끔, Clamp.
- `CameraPreset_2D.pixelSize` 3 → 6.

### 2. 플레이어 Owlet (판 한 장)
- `Owlet_Monster.png`(32×32, 대기 첫 프레임). 캐릭터 영역 21×26 px만 잘라(머티리얼 Tiling·Offset) 키 1.6 m, 발 = 캡슐 바닥.
- `WorldLit`에 알파 잘라내기(`_AlphaClip`/`_ALPHATEST_ON`, `_Cutoff`)를 모든 패스(ForwardLit·ShadowCaster·DepthOnly·DepthNormals)에 추가 → 그림자도 부엉이 모양.
- 새 셰이더 `Game/SilhouetteCutout`: `PC_Renderer` PlayerSilhouette를 Override Mode Material → **Shader**로 바꿔, 원래 머티리얼의 텍스처·잘라내기 값을 받아 실루엣도 부엉이 모양.
- 새 스크립트 `PlayerSpriteBillboard`: 판을 카메라 쪽으로 세우고 바라보는 방향이 화면 왼쪽이면 X 스케일로 뒤집음.
- `Visual` 캡슐 MeshRenderer와 `FacingMarker`는 끔(지우지 않음).

### 3. 2D 픽셀화 끔 (사용자 요청)
- `CameraPreset_2D.pixelSize` 6 → **1**. 코드 변경 없음. 전환 격자 연출은 그대로.

### 4. 두께 + 이동 방향으로 회전 (사용자 요청)
- 카메라 향하기 대신 종이 인형 방식: `Visual/Sprite`를 빈 부모(Y −90°)로 두고 자식 Quad 7장(`Layer0~6`)을 Z 0.12 m에 걸쳐 겹침. `PlayerFacing`이 `Visual`을 돌리는 대로 3D에서 이동 방향을 따라 돎. 2D는 `Visual`이 ±X라 정면.
- 사다리에서만 카메라 쪽으로 세움(판 그림엔 등 모습이 없어서).

### 5. "뒤에서 안 보임" 수정
- 처음엔 `WorldLit`에 양면 그리기(`_Cull`)를 넣었으나 뒷면이 안 그려졌다. 원인을 끝까지 밝히지 못해 되돌림.
- 대신 홀수 판(`Layer1·3·5`)을 Y 180° + X 스케일 −1로 뒤집어, 뒤에서 본 그림(좌우 반전)을 따로 그림. 4방향 화면 캡처로 확인.
- 같이 찾은 문제: 겹친 판끼리 서로 가려서 실루엣이 몸 전체를 하얗게 덮음. `WorldLit` ForwardLit에 스텐실 쓰기(`_StencilRef`, 기본 0, 플레이어 머티리얼 = 1)를 넣고, `SilhouetteCutout`은 스텐실 1(플레이어가 보이는 곳)을 건너뛰게 함.

### 6. 애니메이션 준비 (코드만)
- 방향 전환: 스프라이트 한 장(`SpriteRenderer` + `Animator`)으로 바꾸기로 함. 클립·Controller·씬 작업은 사람이 함.
- `PlayerSpriteBillboard`: `Visual/Sprite`를 카메라 쪽으로 세우고 `SpriteRenderer.flipX`로 좌우.
- 새 `PlayerAnimatorParams`: Speed(수평 속도, 룸 이동 걷기 중 = `MoveSpeed`, 다른 연출 중 = 0), Grounded(걷는 중엔 true), VelocityY, Climbing. 읽기만 함.
- `SilhouetteCutout`: 스프라이트 `_MainTex` 알파로 자르고 flipX(`unity_SpriteProps`) 따름, Cull Off.
- 에디터 작업 안내: `Docs/art-test/animation-guide.md`.
- Owlet 시트: 한 칸 32×32, 대기 `Idle_4`, 이동 `Run_6`, 점프 `Jump_8`의 3번, 낙하는 시트가 없어 `Jump_8`의 6번, 오르기 `Climb_4`(등 모습).

### 7. 애니메이션 적용 (사람, 2026-11-24)
- `animation-guide.md`대로 사람이 에디터 작업: `Visual/Sprite`(SpriteRenderer + Animator), 클립 5개와 `Art/Owlet/Owlet.controller`(Idle·Run·Jump·Fall·Climb, 전부 Any State 전환), 씬 `PlayerSpriteBillboard.viewCamera`·Animator Controller 오버라이드.
- 사다리에 매달려 멈추면(`IsClimbing` + 속도 거의 0) `PlayerAnimatorParams`가 `Owlet_Climb` 첫 프레임(등)으로 되돌리고 `animator.speed` 0. 움직이면 1.

## 지금 상태
- 플레이어는 스프라이트 한 장 + Animator로 동작한다. 씬 저장됨.
- 이 기록 시점 `Owlet.controller` 파일은 가이드와 다르다: 전환 5개 모두 Transition Duration 0.25·Can Transition To Self 켬(상태가 늦게 바뀌는 원인), Any State → Jump/Fall 조건이 `VelocityY`가 아니라 `Speed`(Fall이 재생되지 않음). 가이드 2-4대로 고친다.

## 바뀐 파일·에셋

| 종류 | 경로 | 내용 |
| :--- | :--- | :--- |
| 셰이더 | `Shaders/WorldLit.shader` | 월드 타일 영역 잘라 쓰기·`_PixelsPerMeter`, 알파 잘라내기(전 패스), 스텐실 쓰기 `_StencilRef` |
| 셰이더 | `Shaders/SilhouetteCutout.shader` (새) | 실루엣: 텍스처 알파로 자르기, 스텐실 1 건너뛰기, 스프라이트 flip |
| 스크립트 | `Scripts/Player/PlayerSpriteBillboard.cs` (새) | 스프라이트 카메라 향하기 + flipX |
| 스크립트 | `Scripts/Player/PlayerAnimatorParams.cs` (새) | Animator 파라미터 |
| 머티리얼 | `Materials/ArtTest_Pixel/M_PX_Ground.mat` | Nature tile43, 윗면 띠·채움 영역 |
| 머티리얼 | `Materials/ArtTest_Pixel/M_PX_Owlet.mat` (새) | WorldLit, 알파 잘라내기, 스텐실 1 |
| 설정 | `Settings/CameraPreset_2D.asset` | `pixelSize` 1 |
| 설정 | `Assets/Settings/PC_Renderer.asset` | PlayerSilhouette Override Mode Shader(`Game/SilhouetteCutout`) |
| 프리팹 | `Prefabs/Player.prefab` | `Visual/Sprite`(판 7장), 캡슐 메시·`FacingMarker` 끔 |
| 씬 | `Scenes/Main.unity` | `PlayerSpriteBillboard.viewCamera` 오버라이드 |
| ThirdParty `.meta` | `Nature/.../tile43.png`, `TinyMonsters/.../Owlet_Monster.png` | Point, 압축 없음, 밉맵 끔 (git 제외) |
| 문서 | `Docs/art-test/animation-guide.md`, `Docs/progress/week12.md` | 안내, 진행 기록 |

## 명세와 다른 부분 (시험용)
- 3.6: Kenney 대신 ThirdParty 픽셀 에셋, `_Project/Art/` 복사 없이 원본 직접 참조.
- 3.6 색 역할표: 발판이 붉은색이 아니라 풀·흙색. 플레이어가 흰색 단색 모델이 아니라 Owlet 그림.
- 3.6 바라보는 방향: 사다리에서 등을 보이지 않음(판 그림). 애니메이션 단계에서는 Climb 시트가 등 모습이라 다시 맞춰짐.
- 3.7: 2D 픽셀 크기 6 px → 1(픽셀화 없음).
- `M_Silhouette.mat`은 쓰지 않게 됨(실루엣이 셰이더 오버라이드).

## 남은 문제·결정할 것
- 판 7장 두께는 옆에서 보면 가는 세로줄로 보이고, 애니메이션(스프라이트 한 장)으로 가면 없어진다.
- Sprite-Unlit-Default는 몸 그림자를 드리우지 않는다(발밑 데칼은 있음). 필요하면 `WorldLit`에 스프라이트용 변형이 필요하다.
- 실루엣 Render Objects는 스프라이트로 바꾸면 Filters Queue를 Transparent로 바꿔야 한다(안내 2-5).
- Idle 시트는 캐릭터가 칸 가운데보다 왼쪽이라 뒤집을 때 약 0.15 m 옮겨 보인다.
- `WorldLit` 양면 그리기가 안 된 원인은 밝히지 못했다(판을 뒤집어 우회).
- R2·R3 외 룸, 소품·배경은 Swamp 그대로. 시험을 채택하면 ThirdParty 에셋을 `_Project/Art/`로 복사해야 한다.
