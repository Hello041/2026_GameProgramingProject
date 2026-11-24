# Owlet 애니메이션 적용 안내 (art-test/pixel)

코드는 끝나 있다(`PlayerSpriteBillboard` 수정, `PlayerAnimatorParams` 추가, `Game/SilhouetteCutout` 스프라이트 대응). 아래는 사람이 에디터에서 할 작업이다. `.anim`·`.controller`는 사람이 만든다.

## 1. Owlet 시트 (`Assets/ThirdParty/TinyMonsters/2 Owlet_Monster/`)

모든 시트는 가로 한 줄, **한 칸 32×32 px**. 캐릭터는 칸 바닥(발)에 붙어 있고 대기 자세 키는 26 px.

| 상태       | 파일                              | 프레임 | 쓸 프레임                                                            |
| :--------- | :-------------------------------- | :----- | :------------------------------------------------------------------- |
| 대기       | `Owlet_Monster_Idle_4.png`        | 4      | 0~3                                                                  |
| 이동       | `Owlet_Monster_Run_6.png`         | 6      | 0~5 (5 m/s라 Walk보다 Run이 맞음. `Owlet_Monster_Walk_6.png`도 있음) |
| 점프(상승) | `Owlet_Monster_Jump_8.png`        | 8      | 3 (몸을 편 상승 자세) 한 장                                          |
| 낙하       | 없음 → `Owlet_Monster_Jump_8.png` | 8      | 6 (팔 벌린 하강 자세) 한 장                                          |
| 오르기     | `Owlet_Monster_Climb_4.png`       | 4      | 0~3 (등을 보인 자세라 명세 "사다리에서 등" 과 맞음)                  |

- Jump 시트의 0~2(웅크림)·7(착지)은 쓰지 않는다. 점프가 입력 즉시 떠오르고 착지 경직이 없어서다.
- 참고로 `Push_6`(블록 밀기), `Hurt_4`, `Death_8` 등도 있지만 이번엔 안 쓴다.

## 2. 에디터 작업 (순서대로)

### 2-1. 시트 가져오기 설정

`Idle_4`, `Run_6`, `Jump_8`, `Climb_4` 네 장 각각:

1. Project 창에서 PNG 선택 → Inspector
2. Texture Type: **Sprite (2D and UI)**
3. Sprite Mode: **Multiple**
4. Pixels Per Unit: **16.25** (26 px = 1.6 m. 타일과 같은 16으로 하면 키 1.625 m)
5. Mesh Type: **Full Rect**
6. Filter Mode: **Point (no filter)**
7. Advanced > Generate Mip Maps: **끔**
8. Default 탭 Compression: **None**
9. **Apply**
10. **Sprite Editor** 버튼 → 위쪽 **Slice** → Type: **Grid By Cell Size**, Pixel Size **X 32 / Y 32**, Offset 0, Padding 0, Pivot: **Bottom Center** → **Slice** → 오른쪽 위 **Apply**
11. 잘린 이름: `Owlet_Monster_Idle_4_0` ~ `_3`, `Owlet_Monster_Run_6_0` ~ `_5`, `Owlet_Monster_Jump_8_0` ~ `_7`, `Owlet_Monster_Climb_4_0` ~ `_3`

### 2-2. Sprite 오브젝트 (Player 프리팹)

1. `Assets/_Project/Prefabs/Player.prefab` 더블클릭(프리팹 모드)
2. `Visual/Sprite`(지금의 판 7장)를 이름 **SpriteQuad**로 바꾸고, `PlayerSpriteBillboard` 컴포넌트를 **Remove Component**, 맨 위 체크를 꺼서 비활성
3. `Visual` 우클릭 > **Create Empty** → 이름 **Sprite**
   - Layer: **Player** (자식 없음, 묻지 않음)
   - Transform: Position **(0, −1, 0)**, Rotation (0, 0, 0), Scale **(1.25, 1.25, 1.25)**
     (`Visual` 스케일이 0.8이라: 발 = 몸 중심 −0.8 m = 로컬 −1, 크기 1/0.8 = 1.25)
4. Sprite에 **Add Component > Sprite Renderer**
   - Sprite: `Owlet_Monster_Idle_4_0`
   - Material: **Sprite-Unlit-Default** (원형 버튼 → 검색)
5. **Add Component > Animator** (Controller는 2-4 뒤에 연결)
6. **Add Component > Player Sprite Billboard**
   - Visual: `Visual`
   - Sprite Renderer: 같은 오브젝트의 Sprite Renderer
7. **Add Component > Player Animator Params**
   - Player: 프리팹 루트 `Player`
   - Config: `Assets/_Project/Settings/PlayerMovementConfig`
   - Animator: 같은 오브젝트의 Animator
8. 프리팹 저장(Ctrl+S) 후 나가기
9. 씬 `Main`에서 Hierarchy `Player/Visual/Sprite` 선택 → Player Sprite Billboard **View Camera: `Main Camera`** (프리팹은 씬 카메라를 못 가리켜 씬 오버라이드로 둔다) → 씬 저장
   - 프리팹 **Revert All 하지 않는다**

### 2-3. 클립 만들기

폴더 `Assets/_Project/Art/Owlet/`을 만들어 거기에 저장.

1. Hierarchy `Player/Visual/Sprite` 선택 → **Window > Animation > Animation** (Ctrl+6)
2. **Create** → `Owlet_Idle.anim` 저장 (이때 Animator Controller `Sprite.controller`가 같이 생기면 이름을 **Owlet.controller**로 바꿔 쓴다)
3. 잘린 스프라이트를 프레임 순서대로 타임라인에 드래그
4. Animation 창 오른쪽 위 **⋮ > Show Sample Rate** → Samples 값 입력
5. 왼쪽 위 클립 목록 > **Create New Clip...** 으로 나머지도 같은 방법

| 클립          | 스프라이트       | Samples | Loop Time |
| :------------ | :--------------- | :------ | :-------- |
| `Owlet_Idle`  | `Idle_4_0~3`     | 8       | 켬        |
| `Owlet_Run`   | `Run_6_0~5`      | 12      | 켬        |
| `Owlet_Jump`  | `Jump_8_3` 한 장 | 12      | 끔        |
| `Owlet_Fall`  | `Jump_8_6` 한 장 | 12      | 끔        |
| `Owlet_Climb` | `Climb_4_0~3`    | 8       | 켬        |

- Loop Time은 Project 창에서 `.anim` 선택 → Inspector에서 체크.

### 2-4. Animator Controller (`Owlet.controller`)

1. **Window > Animation > Animator**
2. Parameters 탭 `+`: **Speed** (Float), **Grounded** (Bool), **VelocityY** (Float), **Climbing** (Bool). 이름은 대소문자까지 똑같이
3. 상태 5개: `Owlet_Idle`(기본, 주황색. 아니면 우클릭 > Set as Layer Default State), `Owlet_Run`, `Owlet_Jump`, `Owlet_Fall`, `Owlet_Climb`
4. 전환은 전부 **Any State → 각 상태** 하나씩. 모든 전환: **Has Exit Time 끔**, Settings 펼쳐서 **Transition Duration 0**, **Can Transition To Self 끔**

| 전환                      | 조건 (모두 만족)                                                  |
| :------------------------ | :---------------------------------------------------------------- |
| Any State → `Owlet_Climb` | Climbing **true**                                                 |
| Any State → `Owlet_Jump`  | Climbing **false**, Grounded **false**, VelocityY **Greater 0.1** |
| Any State → `Owlet_Fall`  | Climbing **false**, Grounded **false**, VelocityY **Less −0.1**   |
| Any State → `Owlet_Idle`  | Climbing **false**, Grounded **true**, Speed **Less 0.1**         |
| Any State → `Owlet_Run`   | Climbing **false**, Grounded **true**, Speed **Greater 0.1**      |

- 꼭대기(VelocityY −0.1 ~ 0.1)에선 어느 전환도 안 맞아 직전 상태(Jump)를 유지한다.

5. `Player` 프리팹을 다시 열어 `Visual/Sprite`의 Animator **Controller: `Owlet`** 연결 → 저장

### 2-5. 실루엣 (Render Objects)

1. Project `Assets/Settings/PC_Renderer` 선택 → Inspector 아래 Renderer Features **PlayerSilhouette**
2. Filters > **Queue: Transparent** (Sprite-Unlit-Default는 Transparent 큐라 Opaque 필터에 안 걸린다)
3. Overrides는 그대로: Override Mode **Shader**, Shader **Game/SilhouetteCutout**, Depth Test **Greater**. 이 셰이더가 스프라이트 알파로 자르고 flipX를 따른다

## 3. 확인

1. 2D·3D 대기 / 이동 / 점프 상승 / 낙하 / 사다리 오르기 그림이 바뀌는지
2. ←/→, 3D 이동 방향에 따라 좌우가 뒤집히는지 (스프라이트는 항상 카메라를 향함)
3. 차원 전환·룸 이동 걸어 들어오기 중: 걷는 중엔 Run, 아니면 Idle
4. 발이 바닥에 닿는지 (키 1.6 m)
5. 사다리·포탈·벽 뒤에서 실루엣이 부엉이 모양으로, 뒤집힌 방향대로 나오는지

## 알아둘 점

- Sprite-Unlit-Default는 그림자를 드리우지 않는다. 3D 발밑 그림자(데칼)는 그대로 있다. 몸 그림자가 필요하면 `WorldLit`에 스프라이트용 변형(`_MainTex`·flip)이 따로 필요하다.
- 스프라이트 한 장이라 이전 시험의 두께(판 7장)는 없어진다.
- Run 시트 캐릭터는 칸 가운데, Idle·Walk는 칸 가운데보다 약 2.5 px 왼쪽에 있어, Bottom Center 피벗으로 뒤집으면 대기 자세가 좌우로 약 0.15 m 옮겨 보인다. 거슬리면 Idle 시트만 Custom Pivot X 0.42, Y 0.
- 사다리에 매달려 멈춰 있어도 Climb는 계속 재생된다(속도 파라미터 없음).
- 2-2를 끝내기 전에 플레이하면 `SpriteQuad`의 옛 `PlayerSpriteBillboard`가 참조 없음 에러를 낸다(2-2의 2번에서 지움).
