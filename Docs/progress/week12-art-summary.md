# 12주차 C단계 아트 작업 총정리 (2026-11-24)

브랜치 `art/kenney-owlet`(main에서 분기, 아직 커밋 안 함). 자세한 기록은 `Docs/progress/week12.md`의 "C단계" 절.

## 1. 요청 사항과 결정 (요청 순서)

| # | 요청 | 결정·결과 |
| :--- | :--- | :--- |
| 1 | 아트 방향 확정: Kenney Platformer Kit 로우폴리 지형 + 2D 스프라이트 캐릭터(Owlet). 레벨 배치는 사용자가 에디터에서 직접, 에이전트는 배치 도구·캐릭터·문서 담당 | 확정 |
| 2 | `art/kenney-owlet` 브랜치 생성, 이번에만 `git show <브랜치>:<경로>`로 파일 가져오기 허용(목록 먼저 확인) | lowpoly에서 문서 3개, pixel에서 스크립트 2·셰이더 2·Owlet 애니메이션·가이드 가져옴. `Player.prefab`·`PC_Renderer`는 차이를 보고하고 MCP로 필요한 설정만 맞춤 |
| 3 | pixel의 실험용 `SpriteQuad`, `M_PX_Owlet`은 제외 | 제외 |
| 4 | Owlet 발이 Kenney 바닥에 정확히 닿는지 확인, 어긋나면 `Visual/Sprite` Y로 보정 | 측정 결과 바닥 0.000 = 발 0.000, 보정 불필요 |
| 5 | Kenney `mini-forest`와 `platformer-kit`을 최대한 섞어 쓰기 | 키트별 머티리얼 2개(팔레트가 다름) |
| 6 | 가는 라인형 발판이 아니라 **큰 덩어리**로 지형 잡기 | 배치 도구 `TerrainChunk` 제작 |
| 7 | 도구 방식(에디터 도구 / 고정 크기 프리팹)을 섞기, "일단 해보자" | 도구 + 크기별 프리팹 6종. CLAUDE.md 6절 "에디터 확장은 요청 시에만"의 예외로 승인 |
| 8 | 그리드 스냅 설정 방법 질문 | Unity 6은 메뉴가 아니라 씬 뷰 툴바(처음 안내한 메뉴 경로는 오류였음). 설정 완료 확인 |
| 9 | 덩어리가 2 m마다 나뉘어 보이는 것(이음 자국) 없애기 | 상자 하나 + 월드 타일 셰이더로 바꿈 |
| 10 | 한글로 답변 | 이후 한글 |
| 11 | 둥근 모서리는 유지되게 | Kenney 블록 메시 하나를 **9-slice**로 늘리는 방식(현재 방식) |
| 12 | 두 Kenney 키트의 대부분 에셋을 쓸 수 있게 | 175개 모델 전부 복사, Solid 40 / Deco 135 프리팹 |
| 13 | 간단한 시작 튜토리얼 맵 | L1 이동·점프, L2 착시 다리, L3 차원 전환 |
| 14 | 상자를 플레이어 크기로, 2D에서 플레이어는 픽셀화 제외 | 상자 1.5 m, 플레이어를 도트 필터 뒤에 그림 |
| 15 | 진행 사항과 요청 총정리 문서 | 이 문서 |

## 2. 결과물

### 캐릭터 (Owlet)
- `Player.prefab`: 캡슐·`FacingMarker` 끔, `Visual/Sprite`(SpriteRenderer + Animator `Owlet` + `PlayerSpriteBillboard` + `PlayerAnimatorParams`)
- 스프라이트는 카메라를 향해 Y축으로만 서고 좌우만 뒤집힘, 사다리에서는 옆모습 유지
- 시트는 `Assets/ThirdParty/TinyMonsters/` 원본 직접 참조(라이선스상 복사 금지, git 제외)
- 2D에서도 픽셀화하지 않음: 렌더러 기본 그리기에서 `Player` 레이어를 빼고 Render Objects `PlayerSprite`가 도트 필터 뒤(이벤트 601)에 그림. 깊이 검사는 유지

### 에셋
- Kenney 두 키트 FBX 175개를 `Art/Kenney/Platformer`·`Forest`에 복사(새 GUID, 머티리얼 리맵, 콜라이더 생성 끔)
- 머티리얼(`Materials/Kenney/`, 모두 `Game/WorldLit`): 키트별 원래 색, 역할 색(`M_K_Mover`·`M_K_Altar`는 흑백 팔레트 × 역할 색, `M_K_Pushable`, `M_K_Switch_A/B`, `M_K_Portal`)
- 흑백 팔레트 텍스처 2개(에디터에서 원본을 흑백으로 변환): `Platformer/Textures/colormap_gray.png`, `Forest/Textures/colormap_gray.png`

### 배치 도구 `TerrainChunk`
- 피벗 = 윗면 왼쪽 끝, Z 가운데. `Width`·`Height`만 바꾸면 World BoxCollider와 겉모습이 같은 크기로 바뀜
- 겉모습 = Kenney 잔디 블록 메시 하나를 9-slice로 늘림(둥근 모서리·잔디 테두리 유지, 이음 없음). 늘린 메시는 `Art/Generated/`에 크기별 에셋으로 저장
- 옵션: `Fill To Room Bottom`(룸 카메라 경계 아래 끝까지), `Top Decoration`(작은 꽃·풀, 콜라이더 없음), `Seed`
- 코드는 에디터 전용(`Scripts/Debug/TerrainChunk.cs`, `TerrainChunkTiles.cs`, 설정 `Settings/TerrainChunkTiles.asset`)

### 프리팹 (`Prefabs/Level/`)
- 지형: `TerrainChunk`(8×4), `Chunk_2x2`·`4x2`·`8x2`·`12x4`·`12x6`
- 기믹: `Mover`(덩어리 + `TriggeredMover`), `Altar`, `Switch`, `Ladder_4`, `PushableBlock`, `ExitPortal`, `RoomExit`, `Room`(체크포인트 포함)
- 배경 장식 `Deco/` 11종(3배 크기)
- Kenney 전체 `Kenney/{Platformer|Forest}/Solid`(World BoxCollider, 상자 모양만)·`Deco`(콜라이더 없음)

### 씬
- `Demo`(R1~R7) 부모째 비활성(삭제 안 함)
- `Levels/Room_L1~L3` 시작 튜토리얼, `RunStats.rooms` = [L1, L2, L3], 시작 위치 (4001.5, 1, 0)

| 룸 | 배울 것 | 구성 |
| :--- | :--- | :--- |
| L1 (X 4000) | 이동·점프 | 상자(1.5 m) → 틈 2 → 단차 1 → 단차 1.5 → 틈 3 → 출구 |
| L2 (X 4200) | 착시 다리 | Z 0 틈 8 m를 Z +4 발판이 2D에서만 이어 줌 |
| L3 (X 4400) | 차원 전환 | Z 0 벽(4 m) → 입구 제단에서 3D → Z +4 길로 우회 → 출구 제단에서 2D → 포탈 |

### 문서
- `CLAUDE.md` 3절: Kenney는 `_Project/Art/Kenney/`에 복사·커밋, 재배포 금지 에셋은 `Assets/ThirdParty/`(git 제외) 직접 참조
- `Docs/spec.md` 2.1-7·3.6·3.7: 기반 에셋, 큰 덩어리 배치, 플레이어 스프라이트(좌우만 뒤집기·사다리 옆모습), 플레이어 픽셀화 제외
- `Docs/progress/week12.md`: C단계 기록, 룸 추가 절차(그리드 스냅 포함), "Ln 점검해 줘" 점검 항목 12개

## 3. 명세와 다르게 한 부분
- 이동 오브젝트에 화살표 문양 없음(덩어리 모양 + 주황빛 빨강)
- `Kenney/*/Solid` 소품은 Z 두께가 모델 크기(명세의 발판·벽 2 m와 다름). 길을 막거나 받치는 곳은 `TerrainChunk` 사용
- 전환 연출 격자가 덮는 동안에도 플레이어는 또렷하게 보임(픽셀화 제외의 결과)
- 배경 장식(나무)이 원래 색이라 명세의 "푸른 저채도 배경"과 다름
- `WorldLit` 셰이더에 `_TopEdgeHeight`·`_TopEdgeOnTop` 추가(지금은 안 씀, 기본값이면 영향 없음)

## 4. 미해결·결정 대기
- **플레이어 실루엣이 보이지 않음**(이번 작업 전부터). 벽 뒤에 숨겨도, 이벤트·깊이 검사를 바꿔도 그려지지 않음. 원인 조사 여부 결정 대기
- L2에 제단이 없어 착시 다리가 "뒤쪽 깊이"였음을 3D로 확인할 수 없음. 다리 앞뒤 제단 추가 여부
- 높은 덩어리의 옆면 그라데이션이 길게 늘어나는 것이 괜찮은지
- 제단·포탈 겉모습은 임시

## 5. 사람이 할 작업
1. 미사용 파일 삭제(에이전트 삭제 권한이 막혀 남아 있음): `Materials/Kenney/M_K_Mover_Grass.mat`, `M_K_Mover_Rock.mat`, `M_K_Chunk.mat`, `M_K_Chunk_Mover.mat`
2. 커밋할 때 `Fonts/NotoSansKR-Regular SDF.asset`은 뺀다
3. 다른 PC에서는 `Assets/ThirdParty/TinyMonsters/`를 같은 경로에 받아 둔다(없으면 Owlet이 Missing)
4. 튜토리얼 L1~L3 직접 플레이로 점프 거리·난이도 확인
5. 이후 룸은 `Docs/progress/week12.md`의 "룸 추가 절차"로 배치하고 "Ln 점검해 줘"로 확인 요청
