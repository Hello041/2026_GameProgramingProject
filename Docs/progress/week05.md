# 5주차 진행 상황 (2026-10-27)

기준 문서: `Docs/prompts/week05.md`, `Docs/spec.md` 2.2·3.5절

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
- 씬 `Assets/_Project/Scenes/Main.unity` 생성: `Main Camera`(0,1,-10), `Directional Light`, `GameRoot`(GameRoot+RunStats+DebugKeys), `ResetProbe` 큐브(targetRenderer 연결)
- 씬 저장, Build Settings 씬 목록을 Main 하나로 변경 (종료 전 File > Save Project 필요 — 디스크 반영 미확인)

## 남은 일 (사람이 할 작업)
1. 한글 폰트(예: Noto Sans KR)로 TMP Font Asset 생성 (기본 폰트는 한글 없음)
2. Canvas(Screen Space Overlay, Scale With Screen Size 1920×1080) + EventSystem(InputSystemUIInputModule)
3. 패널 3개: `ReadyPanel`(TitleText "제목 미정", ControlsText, StartButton "게임 시작"), `HudPanel`(투명, TimeText), `ResultPanel`(ClearTimeText, SwitchCountText, FallCountText, RestartButton "다시하기", TitleButton "처음으로")
4. 값 텍스트 4개에 `RunStatsText` 추가 — RunStats는 GameRoot 오브젝트, Text는 자기 자신
   - TimeText: ElapsedTime / `{0}`
   - ClearTimeText: ElapsedTime / `클리어 시간  {0}`
   - SwitchCountText: DimensionSwitchCount / `전환 횟수  {0}`
   - FallCountText: FallCount / `낙하 횟수  {0}`
5. Canvas에 `StatePanelSwitcher` 추가, 패널 3개 연결
6. 버튼 OnClick → GameRoot: Start=`StartGame()`, Restart=`RestartGame()`, Title=`ReturnToTitle()`
7. 씬 저장 후 완료 기준 확인 (Ready만 보임 → 시작 시 타이머 → F1 결과 → 다시하기 시 ResetProbe 복구·타이머 0 → 처음으로 시 기록 0 → 10회 반복 오류 없음)
8. 커밋 (아직 커밋 안 함). `Assets/Settings/Mobile_RPAsset.asset`, `ProjectSettings/SceneTemplateSettings.json`은 Unity가 자동 변경한 것이므로 확인 후 포함 여부 결정

## 명세와 다르게 한 부분
- 디버그 키는 `GameInput.inputactions` 대신 `Keyboard.current` 직접 사용 (디버그 전용 코드라 게임 입력 액션에 섞지 않음)
- 주차 파일 경로가 `Docs/weeks/`가 아니라 `Docs/prompts/`에 있음
