# 5주차 진행 상황 (2026-10-30 갱신, 완료)

기준 문서: `Docs/prompts/week05.md`, `Docs/spec.md` 2.2·3.5절
커밋: `01c8dd9 feat: 스켈레톤 - Ready/Playing/Result 게임 루프`

## 완료

### 스크립트 (컴파일 오류 없음)
| 파일 | 내용 |
| :--- | :--- |
| `Scripts/Core/GameRoot.cs` | 싱글톤, `[DefaultExecutionOrder(-100)]`, `GameState`(Ready/Playing/Result, `TODO(11주차): Paused`), `OnStateChanged`, `StartGame/ClearGame/RestartGame/ReturnToTitle`, `Register/Unregister` |
| `Scripts/Core/IResettable.cs` | `IResettable.OnReset(ResetScope)`, `ResetScope`(Respawn/Room/Full) |
| `Scripts/Core/RunStats.cs` | 경과 시간(Playing에서만), 전환·낙하 횟수, Full 리셋 시 0. `AddDimensionSwitch/AddFall`은 호출 미연결 |
| `Scripts/UI/StatePanelSwitcher.cs` | 상태별 패널 켜기·끄기 (Ready/Hud/Result 패널 참조) |
| `Scripts/UI/RunStatsText.cs` | TMP 텍스트 하나에 기록 하나 표시 (Stat 종류 + `{0}` 형식 문자열) |
| `Scripts/Debug/DebugKeys.cs` | F1 즉시 클리어, F2 즉시 재시작 (`Keyboard.current` 직접 사용) |
| `Scripts/Debug/ResetProbe.cs` | Playing 중 상승·회전·색 변화, 리셋 시 원상복구 |

### MCP로 한 에디터 작업
- 레이어 `Player`(8), `World`(9), `Interaction`(10) 등록
- 씬 `Assets/_Project/Scenes/Main.unity` 생성: `Main Camera`, `Directional Light`, `GameRoot`(GameRoot+RunStats+DebugKeys), `ResetProbe` 큐브(targetRenderer 연결)
- Build Settings 씬 목록을 Main 하나로 변경

### 사람이 한 에디터 작업
- 한글 TMP 폰트 `Fonts/NotoSansKR-Regular SDF.asset` 생성
- Canvas(Screen Space Overlay, Scale With Screen Size 1920×1080) + EventSystem(InputSystemUIInputModule)
- 패널 3개
  - `ReadyPanel`: TitleText, ControlsText, StartButton "게임 시작"
  - `HudPanel`: TimeText
  - `ResultPanel`: ClearTimeText, SwitchCountText, FallCountText, RestartButton "다시하기", TitleButton "메인으로"
- `RunStatsText` 4개 연결 (TimeText `{0}`, ClearTimeText `클리어 시간  {0}`, SwitchCountText `전환 횟수 {0}`, FallCountText `낙하 횟수 {0}`)
- Canvas에 `StatePanelSwitcher`, 패널 3개 연결
- 버튼 OnClick → GameRoot 오브젝트: Start=`StartGame()`, Restart=`RestartGame()`, Title=`ReturnToTitle()`
  - StartButton에 처음에 `GameRoot.cs` 스크립트 파일이 연결되어 있던 것을 씬의 GameRoot 오브젝트로 바로잡음
- 플레이 확인 후 커밋 (콘솔에 게임 스크립트 오류 없음. 10회 반복 결과는 따로 기록하지 않음)

## 명세와 다르게 한 부분
- 디버그 키는 `GameInput.inputactions` 대신 `Keyboard.current` 직접 사용 (디버그 전용 코드라 게임 입력 액션에 섞지 않음)
- 주차 파일 경로가 `Docs/weeks/`가 아니라 `Docs/prompts/`에 있음
- TitleText 문구가 "제목 미정"이 아니라 "메인 타이틀"

## 참고
- F1은 즉시 클리어(Result 전환)라 결과 화면에서 이어 하기는 없음. 일시정지·이어하기는 11주차 `Paused`에서 구현
- 결과 화면의 전환·낙하 횟수 표시는 명세 2.2(130~131행)에 있는 항목. 빼려면 명세도 함께 수정
- 결과 화면 형식 문자열의 `{0}` 앞 공백이 클리어 시간(2칸)과 횟수(1칸)가 달라 줄이 안 맞아 보일 수 있음
