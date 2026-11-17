# THE LAST ROOM — Progress Log

- 최종 갱신: 2026-11-15
- 기준 명세서: `Docs/STORY_BIBLE.md` (`TLR-STORY-001` v1.0)

## 1. 완료된 작업
- **Phase 1~2**: 1인칭 컨트롤러(`FirstPersonController`), 4개 층 호텔 맵(`Floor_1`~`Floor_4`, `Room_201`~`Room_404`), 엘리베이터(`1`~`4`키 이동), 사건 수첩 기본 UI(`CaseNotebookController`, `MalgunGothic_TMP`) 구현 및 저장.
- **Phase 3 (1~3층 1차 구현 및 Play 검증)**:
  - `DocumentViewerController`, `ClueInspectable`, `ClueInteractor`(거리·벽 가림 차단), 증거 대조(`CaseComparisonRule`), 목표 완료 추적(`completionRecordIds`), 런타임 보강(`_runtimeOverrides`) 구현.
  - 1층(프런트·복도 안내판·빨래방), 2층(`Room_201`~`Room_204`), 3층(`Room_301`~`Room_304`) 조사 대상 배치 및 Play Mode API 검증 통과.
- **공식 스토리 명세서 동기화 (2026-11-15)**:
  - `Docs/STORY_BIBLE.md` 전체 인식 완료.
  - `Docs/GAME_DESIGN.md`, `Docs/TECHNICAL_DESIGN.md`, `Docs/DEVELOPMENT_PLAN.md`, `Docs/PROGRESS.md` 생성 및 `.agent/rules/story-bible.md` Workspace Rule 등록.

## 2. STORY_BIBLE.md 대비 현재 1~3층 차이점 (후속 정합화 대상)
`Docs/STORY_BIBLE.md` 추가 이전에 구현된 1~3층 데이터 중 아래 항목은 공식 명세서와 차이가 있어 향후 승인된 Phase에서 정렬이 필요하다:
- **1층**: `E00` 유품 편지 원문, `E01` `22:10` 체크인 표기, `E04` `23:23~23:32` 정산 시각.
- **2층**: `E05` `22:40` 다툼 및 협박 원문, `E06` `23:18~23:32` 202호 인터뷰 시간 범위, `E07` `1107` 날짜 PIN 힌트, `E08` 201호 마스터키 운영 지침(현재 201호는 정비표로 배치됨).
- **3층**: `E09` `23:27` 주유소 CCTV·15분 거리, `E10` 302호 내선전화 규칙(현재 302호는 공실 점검표/열쇠 사본으로 배치됨), `E11` 303호 심야 청소·세탁 미배정(현재 303호는 소리 전달 관찰로 배치됨), `E12` 부검 가능 시간 `23:20~23:50`.

## 3. 미구현 항목 (남은 개발 범위)
- 4층 전체 조사 콘텐츠 (`401`~`404`, `E13`~`E15`)
- 404호 금고 퍼즐 (`1107`) 및 `E16`~`E19` 열람
- 최종 사건 보고서 (`Q01`~`Q05`) 및 엔딩 3종 (`END_TRUE`, `END_NORMAL`, `END_BAD`) + 재시작
- 공포 이벤트 (`H01`~`H10`) 및 20분 플레이테스트
