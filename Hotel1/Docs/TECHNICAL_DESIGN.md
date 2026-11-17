# THE LAST ROOM — Technical Design Document

- Unity 버전: `6000.0.83f1` (URP, `activeInputHandler: 1` New Input System 전용)
- 메인 씬: `Assets/Scenes/HotelPrototype.unity`
- 폰트/UI: `Canvas` + `TextMeshPro` (`Assets/Fonts/MalgunGothic_TMP.asset`)

## 1. 구현된 핵심 시스템 (`Assets/Script/`)
- **플레이어 (`FirstPersonController.cs`)**: `CharacterController` 기반 WASD 이동, 마우스 시점(상하 각도 제한), `Esc` 커서 해제 및 클릭 복구, `SetNotebookOpen(bool)` 입력 잠금 및 동일 프레임 `Esc` 충돌 방지, `TeleportTo(Vector3)`.
- **엘리베이터 (`ElevatorManager.cs`, `ElevatorCab.cs`)**: 4개 층(`Floor_1`~`Floor_4`)이 동일 높이(Y=0)에 공간 분리 배치됨. `Cab_Trigger` 내부에서 숫자키 `1`~`4` 입력 시 문 닫힘 → 텔레포트 → 문 열림 순으로 전환. `IsOpen` 상태의 UI가 열려 있으면 입력 차단.
- **조사 및 문서 UI (`ClueInspectable.cs`, `ClueInteractor.cs`, `DocumentViewerController.cs`)**:
  - 카메라 정면 `2.8m` 이내 `Physics.Raycast(..., QueryTriggerInteraction.Ignore)`로 가림(벽/카운터) 차단.
  - `Document` / `Observation` / `Bell` 모드 지원, 최초 획득 시 `수첩에 기록됨` 1회 표시.
- **사건 수첩 및 데이터 (`CaseDatabase.cs`, `CaseRecordData.cs`, `PersonProfileData.cs`, `CaseNotebookController.cs`)**:
  - `ScriptableObject` 기반(`Assets/Data/Notebook/CaseDatabase.asset`).
  - 런타임 해금 집합(`_unlockedRecordIds`, `_unlockedGoalIds`), 런타임 보강 오버라이드(`_runtimeOverrides`), 다중 조건 증거 대조(`CaseComparisonRule`), 목표 완료 조건(`CaseGoalData.completionRecordIds`).

## 2. 향후 추가 예정 기술 모듈 (미구현)
- **404호 금고 퍼즐 UI**: 4자리 PIN(`1107`) 입력/지우기/확인/닫기, 성공 시 `E16`~`E19` 열람 해금, 재방문 시 열림 상태 유지.
- **최종 사건 보고서 UI (`Q01`~`Q05`)**: 필수 18개 단서 확인 시 활성화, 미수집 근거 보기 비활성화, 100점/100점 미만/Q01 오답 분기 채점.
- **엔딩 및 재시작 흐름**: `END_TRUE` / `END_NORMAL` / `END_BAD` 결과 화면 및 게임 상태 초기화·재시작.
- **공포 이벤트 컨트롤러 (`H01`~`H10`)**: 세션당 1회 트리거, 자막/텍스트 피드백 및 기존 음향/조명 활용.
