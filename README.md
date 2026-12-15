# Owlet's View

2D 옆모습 화면과 3D 공간을 오가며 길을 찾는 퍼즐 플랫포머입니다.

2D에서는 화면에 보이는 대로 밟고 건너며, 테두리만 보이는 발판은 지금 차원에서는 밟을 수 없습니다.

2D에서는 깊이가 사라져서, 실제로는 멀리 떨어진 발판도 화면에서 이어져 보이면 건널 수 있습니다.

## 실행

제출한 빌드 압축을 모두 풀고 `OwletsView.exe`를 실행합니다(Windows). 이 저장소에는 빌드가 들어 있지 않습니다.

| 키 | 동작 |
| :--- | :--- |
| 방향키 | 이동, 2D에서 사다리 오르내리기 |
| `Space` | 점프 |
| `E` | 제단에서 2D ↔ 3D 전환, 허브 입구 들어가기 |
| `F` (누르고 있기) | 3D에서 블록 잡고 밀기 |
| `R` (0.5초) | 룸 다시 시작 |
| `ESC` | 일시정지 |

## Unity에서 열기

1. Unity **6000.3.11f1**을 준비하고 저장소를 받습니다. 아직 Unity로 열지 않습니다.
2. 플레이어 그림은 재배포할 수 없는 에셋이라 저장소에 없습니다. CraftPix의 **Tiny Monsters**(craftpix.net)를 받아 아래 4개를 `Assets/ThirdParty/TinyMonsters/2 Owlet_Monster/`에 넣습니다.
   - `Owlet_Monster_Idle_4.png`
   - `Owlet_Monster_Run_6.png`
   - `Owlet_Monster_Jump_8.png`
   - `Owlet_Monster_Climb_4.png`
3. 같은 폴더에 이미 있는 `.meta` 파일은 **덮어쓰거나 지우지 않습니다**. 그림을 넣기 전에 Unity를 열면 `.meta`가 지워질 수 있습니다. 그때는 Unity를 닫고 `git restore Assets/ThirdParty`로 되살립니다.
4. 프로젝트를 열고 `Assets/_Project/Scenes/Main.unity`를 실행합니다.

그림을 넣지 않아도 프로젝트는 열리지만 플레이어가 보이지 않습니다.

## 폴더

| 위치 | 내용 |
| :--- | :--- |
| `Assets/_Project/Scripts/` | 게임 코드. 2D 착시 판정은 `Player/PlayerBody.cs` |
| `Assets/_Project/Shaders/` | 2D 도트 화면, 조명 전환 셰이더 |
| `Assets/_Project/Scenes/Main.unity` | 게임 씬 |
| `Docs/spec.md` | 기획 명세 |
| `Docs/progress/` | 주차별 작업 기록 |

## 외부 자료

| 자료 | 라이선스 |
| :--- | :--- |
| Kenney 모델·UI (kenney.nl) | CC0 |
| CraftPix Tiny Monsters, Owlet (craftpix.net) | CraftPix 라이선스, 저장소에 미포함 |
| Neo둥근모 (neodgm.dalgona.dev) | SIL OFL 1.1, 전문은 `Assets/StreamingAssets/Licenses/` |

코드와 레벨 배치에는 Claude Code와 [Unity MCP](https://github.com/CoplayDev/unity-mcp)를 사용했습니다. 효과음과 배경음악은 `Docs/tools/`의 스크립트로 합성했습니다.
