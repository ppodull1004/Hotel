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

## 4. Codex 인수인계 (2026-12-15)

- 루트 `AGENTS.md`와 `Docs/HANDOVER.md`를 추가했다. 공식 스토리 전문, 실제 씬과 객실별 조사 연결, 기존 개발 문서와 Antigravity 설정을 대조했다.
- 마지막 완료 단계는 기록상 Phase 3의 1~3층 1차 구현이다. 1~3층 공식 단서 정합화와 4층 조사 콘텐츠가 남아 있다. 현재 빌드 목록이 `SampleScene`만 포함하는 문제와 마지막 전화 목표의 완료 조건 누락을 기록했다.
- Unity 내장 Roslyn으로 현재 런타임·Editor C# 어셈블리를 임시 출력에 재컴파일했다. 둘 다 종료 코드 0이었다. 이번 인수에서 Play Mode, Windows 빌드 및 20분 동선은 미검증이다.
- 기존 Unity CLI와 Pipeline의 재사용 경로 및 Codex MCP 설정 미리보기를 확인했다. 활성 Editor 연결을 확인하지 못했다. Antigravity의 빈 MCP 설정 파일에서 JSON 파싱 오류가 확인됐다.
- 개발 관리 문서 작업만 수행했다. 기존 미커밋 폰트 수정과 이전 진행 기록을 보존했다.

## 5. Codex와 실제 Unity Editor 연결 (2026-12-15)

- 기존 Antigravity Unity 플러그인 `0.1.9-beta`, Unity CLI `1.0.0-beta.8`, 프로젝트의 `com.unity.pipeline 0.9.1-exp.1`을 확인했다. Antigravity의 MCP 설정 파일은 0바이트였고 기존 Unity CLI의 stdio 서버를 Codex에 등록했다. 새 패키지 설치 없이 사용자 설정의 기존 항목을 보존했다.
- `C:\Hotel\Hotel1`의 Main Editor(`6000.0.83f1`)에서 활성 `HotelPrototype`과 166개 MCP 도구를 확인했다. Windows에서 Pipeline의 탐색 파일은 해당 사용자 권한이 필요하다. 현재 Codex 세션에서 승인된 로컬 실행으로 stdio 서버 연결을 직접 검증했다. 새 Codex CLI 세션에서 등록 항목을 불러오려면 현재 CLI 종료 후 프로젝트 폴더에서 `codex mcp list`와 `codex resume`을 사용한다.
- 실제 씬 Hierarchy, `Player`, CharacterController, FirstPersonController의 Inspector 필드·카메라 참조, Directional Light와 Console을 조회했다. Console 표본에서 오류와 경고가 각각 0개였다. Scene View, 실제 Game View 오버레이, Main Camera 캡처를 생성해 확인했다. PNG는 프로젝트의 `.utmp/unity-live-captures/`에 있다.
- 임시 가산 씬을 만들고 큐브의 위치, URP/Lit 색상 및 방향광 강도를 변경했다. 저장·재로딩 후 값이 유지됨을 확인하고 임시 씬과 머티리얼을 정리했다. `HotelPrototype` 활성 상태와 원본 씬·PlayerSettings를 보존했다. 실시간 검증 중 TextMeshPro가 업데이트한 동적 아틀라스 사본을 별도 보관하고 기존 미커밋 폰트 파일은 검증 이전 해시와 일치하는 본으로 복원했다.
- Play Mode 시작과 종료를 실제 Editor에서 확인했다. 초기 프레임 정체는 Editor 포커스, 세션용 자동 틱 및 런타임 백그라운드 실행을 적용한 뒤 프레임 14→75 진행으로 구분했다. 검증 후 Edit Mode와 원래 백그라운드 실행 상태를 복구했다. 키보드·마우스로 플레이하는 수동 통합 테스트와 전체 조사 동선 검증은 남아 있다.

## 6. PHASE B-1 스토리 적용 및 실제 Editor 검증 (2026-12-15)

- `HotelPrototype`이 유일한 활성 빌드 씬이며 `SampleScene`은 비활성화됐다. 실제 Editor에서 URP PC 설정, 1층 로비 시작, 전체 씬 Missing Script 0개를 확인했다. 마지막 컴파일 상태 및 Play Mode Console 표본은 오류 0개·경고 0개였다. 기존 Unity 버전, URP, Input System 및 패키지를 유지했다.
- 기존 E00~E19의 공식 기록 20개와 D01~D12의 비교 조건을 보존했다. 로비·빨래방과 1~4층의 배치를 검증했다. E00 자동 확보, 필수 18개·선택 2개 분류, E01~E15의 시선 도달과 문서·수첩 일치, 중복 차단, 인물·시간표 갱신, 402호 교환기부터 시작한 교차 층 조사에서 마지막 전화 목표 완료를 확인했다. D01~D03과 D06은 수집된 근거로 실행됐으며, E16~E19가 필요한 대조는 잠금 상태를 보존했다.
- 연동된 실제 Editor의 원격 Play Mode가 초반 프레임에서 정체되는 현상을 재현했다. `Run In Background`를 프로젝트 설정으로 저장하고 실제 Play Mode에도 적용된 것을 확인했다. 원격 Editor의 연속 진행은 확보하지 못해 프레임 단위로 검증했다. 이번 환경에서 실제 키보드·마우스 입력을 통한 WASD·시점·숫자키·E/N/Esc 조작은 미검증이다.
- 실제 Play Mode API로 12개 객실의 복도 통로를 CharacterController 크기의 캡슐 충돌 검사로 확인했다. 로비 벽 충돌, 1→2→3→4→1층 엘리베이터 이동·도착·문 열림·콜라이더 해제·플레이어 이동 복구를 별도로 검증했다. 문서와 수첩의 동시 열기 차단, UI 종료 후 커서 복구, 실제 긴 한글 문서의 스크롤을 확인했다.
- Game View에서 수첩 목표 문구가 첫 탭을 덮는 문제를 발견했다. 실제 Editor에서 수첩 제목·탭·진행 목표 및 대조 버튼의 행을 분리하고 문서 본문·출처·조사 안내 크기를 확대해 `HotelPrototype`에 저장했다. 재캡처에서 행이 겹치지 않고 한글 글리프와 긴 문서 스크롤이 정상임을 확인했다.
- 404호 금고는 기존 오브젝트에서 잠금 안내만 표시한다. E16~E19의 네 기록 참조를 확인했고 조사·수첩 획득 경로 모두에서 접근이 차단됐다. B-2에서 실제 PIN 입력 및 금고를 열었을 때의 증거 해금을 구현할 수 있다. B-1의 전체 실물 입력·Windows 실행 파일·20분 플레이 검증은 남아 있다.
- 로비, 201호, 304호, 404호, 문서, 수첩 및 금고 캡처와 자동화 결과는 `.utmp/b1-game-view/`에 있다. Editor 저장 시 생성된 한글 아틀라스 사본은 따로 보관했고 기존 미커밋 폰트는 작업 전 해시와 일치하도록 복원했다. 복구용 체크포인트는 `.utmp/phase-b1-live-checkpoint.zip`이다.

## 7. PHASE B-2 금고·최종 보고서·엔딩 (2026-12-15)

- 기존 404호 금고의 위치와 조사 컴포넌트를 유지했다. 금속 키패드, 네 자리 입력, 숫자열·숫자패드, 삭제·초기화, 오류 피드백, 힌트, 실제 금고 문과 다이얼의 회전을 연결했다. 올바른 PIN으로 문이 열린 뒤 E16을 등록한다. E17~E19는 금고 증거 화면에서 각각 열람해야 등록되며 기존 문서 뷰어와 수첩을 사용한다.
- 공식 단서 E00~E19와 대조 D01~D12의 B-1 데이터와 기존 GUID를 유지했다. 실제 Play Mode에서 개방 전 E16~E19 차단, 개방 후 개별 획득, 중복 방지, 교차 순서 수집 및 마지막 전화 목표 완료를 확인했다. 선택 단서 없이 18개 필수를 확인해 보고서를 열었고, 선택 단서까지 확보한 세션에서 D01~D12를 모두 실행했다.
- 보고서는 1층 프런트의 서류 또는 수첩 버튼/R키로 연다. Q01~Q05의 결론·확보된 근거 선택, 수정, 작성 진행도, 제출 확인·취소, 미작성·미확보·중복 제출 제한을 연결했다. 1920×1080, 1366×768 및 16:10 Game View에서 보고서 화면 경계를 확인했다.
- TRUE(100점), NORMAL(80점), BAD(90점)의 실제 화면, 점수와 결과 화면을 개별 확인했다. 장부·404호 전화·4층 엘리베이터별 카메라와 페이드가 있다. TRUE는 기존 호출 벨을 재사용하고 전화 및 카트 음향은 연결 필드를 마련했다. 결과에는 실제 경과 시간, 공식/필수/선택 단서 수, 판단과 근거 정확도, 다시 플레이 및 종료 동작이 표시된다.
- 세 엔딩에서 다시 플레이 버튼으로 씬을 다시 열어 1층 로비, E00만 확보된 수첩, 잠긴 금고, 초기 엘리베이터·보고서·모달과 `Time.timeScale=1`을 확인했다. B-2 최종 어셈블리 컴파일 오류, 씬 Missing Script, 라이브 Console의 오류 및 경고가 모두 0개였다.
- 실제 Editor에서 일시정지·프레임 제어 없이 프레임이 연속 진행했다. E키, 숫자열·숫자패드, Backspace/Delete, Enter, Esc는 New Input System 가상 키로 검증했다. 실제 마우스·키보드의 전체 플레이, Windows 실행 파일 종료, 20분 플레이타임 및 전화·카트 전용 오디오는 후속 검증 또는 제작 항목이다.
- 카메라·UI 캡처와 자동화 결과는 `.utmp/b2-game-view/`에 있다. Editor 저장에서 생긴 한글 아틀라스는 별도로 보관하고 기존 미커밋 폰트 파일은 B-1 체크포인트와 같은 바이트로 복원했다. B-2 복구 체크포인트는 `.utmp/phase-b2-live-checkpoint.zip`이다. Phase C의 메인 메뉴에서는 기존 `HotelPrototype`을 플레이 씬으로 연결할 수 있다.

## 8. PHASE C 전체 게임 흐름 및 메뉴 시스템 완성 (2026-12-15)

- `HotelPrototype.unity`를 유일한 활성 빌드 시작 씬으로 유지하면서 루트에 `GameFlowSystem`(`GameFlowController`, `GameSettingsManager`, `GameAudioRouter`)을 연결했다. 기존 PHASE B-2의 플레이어, 엘리베이터, `E00`~`E19`, `D01`~`D12`, 404호 금고(`1107`), 최종 보고서(`Q01`~`Q05`), TRUE/NORMAL/BAD 엔딩 및 재시작 로직을 그대로 보존했다.
- **메인 메뉴 및 3D 배경**: 실제 1층 로비 공간(프런트 데스크·호출 벨·장부·열쇠 보관함)을 영화적 구도(`FOV 44°`, 미세 카메라 드리프트)로 비추는 전용 `MainMenuCamera`와 어두운 차콜·에스프레소·황동·아이보리 디자인 시스템(`GameFlowView`, `MenuButtonFx`)을 구성했다. 새 게임·설정·조작 방법·게임 종료 4개 메뉴와 호버·선택 연출을 구현했고, 메인 메뉴에서는 플레이어 이동·시점·조사·수첩·엘리베이터 입력을 완전히 차단했다.
- **인트로 및 게임 시작 흐름**: `STORY_BIBLE.md` 공식 설정과 `E00` 원문(스포일러 제외)을 5개 비트(약 36초) 페이드 연출과 `Space`/`Esc`/버튼 건너뛰기로 구현했다. 종료 또는 건너뛰기 후 1층 로비 `(0, 1.05, -3)`에서 `E00` 중복 없이 조사를 시작하며, 상단 좌측에 첫 조사 목표와 최소 키 안내 HUD를 표시했다가 자동 페이드아웃한다.
- **설정 및 오디오 라우팅**: 그래픽(해상도·전체/창 모드·품질·VSync·URP `Volume` `ColorAdjustments`/`LiftGammaGain` 밝기·감마), 사운드(전체·배경음·효과음 볼륨, `GameAudioRouter`로 PHASE E 연동 구조 및 로비 앰비언스·UI/호출벨 SFX 연결), 조작(마우스 감도·Y축 반전)을 즉시 적용하고 `PlayerPrefs`로 저장·복원·기본값 초기화하도록 구현했다.
- **일시정지·확인창·엔딩 연결·Esc 우선순위**: `GameFlowController`(`-30`)와 `LateUpdate` 우선순위 및 `DocumentViewerController.ClosedThisFrame`·`CaseNotebookController.ClosedThisFrame`·`CaseFinaleController.BlocksInput`을 연동해 하위 UI 닫기 시 일시정지 동시 열림을 차단했다. 일시정지 시 `Time.timeScale=0` 및 조작 잠금, 계속하기 시 복구, 재시작·메인 메뉴 복귀·종료 전 확인창을 연결했다. 결과 화면(`CaseFinaleView`)에 `메인 메뉴로 돌아가기` 버튼을 추가하고, 재시작/복귀 시 사건 진행 데이터와 `Time.timeScale=1`을 초기화하되 사용자 설정은 유지하도록 했다.
- **검증 결과 (실제 Unity Editor Play Mode)**:
  - API·상태 검증: Missing Script 0개, 빌드 시작 씬(`HotelPrototype.unity`) 확인, 메인 메뉴 입력 차단, 설정 적용·`PlayerPrefs` 저장·기본값 복원, `E00` 유지 및 1층 로비 시작, 1층 장부 조사·수첩 상호 배제, 일시정지(`Time.timeScale=0`)·확인창·계속하기 복구, TRUE 보고서 제출→결과 화면→재시작(진행 초기화+설정 유지)→메인 메뉴 복귀 전 항목 통과(`failures=0`).
  - 가상 키보드 입력 검증(`New Input System` `KeyboardState` `Key.Escape`): 문서 열림 중 `Esc` → 문서만 닫힘(`Playing` 유지), 일반 조사 중 `Esc` → `Paused`(`TimeScale=0`), 일시정지 중 `Esc` → `Playing`(`TimeScale=1`, `Cursor=Locked`) 3단계 연속 통과.
  - Game View 7종 캡처 및 시각 검토·개선(슬라이더 6px 황동 트랙 정렬, 메인 메뉴 3D 카메라 구도 조정, 조작 안내 가독성 보강) 완료: `.utmp/c-game-view/01_main_menu.png`~`07_results.png`.
  - 컴파일 오류 0건, Play Mode Console 오류 0건, 경고 0건. 기존 미커밋 폰트(`MalgunGothic_TMP.asset`) 해시 보존 및 복구 체크포인트 `.utmp/phase-c-live-checkpoint.zip` 확보.
  - 미검증 항목: 실제 물리 키보드·마우스를 사용한 장시간 수동 조작, Windows Standalone 빌드에서의 실제 해상도·창모드 전환 및 `Application.Quit()` 종료, 20분 플레이타임.

## 9. PHASE D-1 고품질 그래픽 기반 구축 및 대표 공간 완성 (2026-12-15)

- **공식 아트 디렉션 및 에셋 출처 문서화**: `Docs/ART_DIRECTION.md`와 `Docs/ASSET_CREDITS.md`를 생성했다. Poly Haven에서 라이선스가 명확한 CC0 1.0 PBR 텍스처 12종(주요 건축 표면 2K 5종, 가구·직물·금속 1K 7종)을 `Assets/Textures/PBR/`로 확보했다.
- **URP PBR 머티리얼 시스템 (`Assets/Materials/HotelPBR/`)**: 총 25종의 URP Lit 머티리얼과 타일링 보정 변형(`Assets/Materials/HotelPBR/Tiled/`)을 구축했다. 외부 Roughness 맵을 Unity URP `MetallicGlossMap`(Alpha = `1 - Roughness`)으로 변환하고, `beige_wall_001` 기반에 `quatrefoil_jacquard_fabric` 노멀을 결합해 2000~2010년대 변색된 한국형 호텔 벽지 재질을 구현했다. 액자용 묵직한 풍경화 텍스처 2종도 생성해 적용했다.
- **자체 제작 3D 메시 및 재사용 프리팹**: `Assets/Meshes/Hotel/`에 베벨 박스·슈퍼엘립소이드 베개·드레이프 이불·단면 곡면 주름 커튼·선반 가공(Lathe) 호출 벨·천장 등기구·커튼 피니얼·테이퍼드 가구 다리·금고 다이얼·경사 전화기·곡면 수화기 등 15종 메시를 생성하고, `Assets/Prefabs/Hotel/`에 12종의 표준 객실 프리팹(`HotelBed`, `HotelNightstand`, `HotelDresser`, `HotelDesk`, `HotelChair`, `HotelCurtain`, `HotelSafeVisual`, `HotelTelephone`, `HotelLuggage`, `HotelRoomDoor`, `HotelCeilingLight`, `HotelWallTrim`)과 5종의 로비·장식 프리팹을 구축했다(시각 프리팹과 스토리 상호작용 오브젝트 분리).
- **1층 로비 & 201호 전면 개선 (`HotelPrototype.unity`)**:
  - 1층 로비: 화강석 타일 바닥·버건디 러너 카펫, 격자 호두나무 천장·등기구 3기, 전 벽면 웨인스코팅·걸레받이·체어레일·크라운 몰딩, 남측 잠긴 유리 이중 출입문, 북측 복도 포털·1층 복도 천장 마감, 패널형 프런트 데스크와 화강석 상판·황동 스탠드, 기존 상호작용 소품(`ServiceBell`, `GuestLedger`, `FrontPhone`, `KeyCabinet`, `FrontDeskCabinet`, `FloorDirectorySign`)의 in-place 시각 교체, 동측 가죽 라운지 소파·암체어·커피테이블·플로어 램프·액자·건조 화분 배치.
  - 201호 표준 객실: 낡은 버건디 카펫, 4면 변색 다마스크 벽지(인접 203호 공유벽·복도벽 내부 마감 및 구형 `TextMesh` 203호 번호판 투과 현상 `TextMeshPro` 교체로 해결), 석고 천장·천장 등기구, 출입구 문틀·내부 열림 6패널 문짝, 12종 프리팹 기반 전 가구 교체, 침대 협탁 갓 램프·액자 2점 배치, `E08`(`Room201_MaintenanceSheet`) 보존.
- **시각 검토·개선 및 회귀 검증 (Unity Editor Play Mode)**:
  - 개선 전(`.utmp/d1-game-view/before/`)과 개선 후(`.utmp/d1-game-view/after/`) 8개 시점(메인 메뉴·로비 입구·프런트 데스크·로비 복도·201호 입구/침대/책상/커튼)을 1920×1080 Game View로 캡처·비교했다. 1차 캡처 검토에서 발견한 붉은 벽지 색조, 커튼 양면 노멀 얼룩, 203호 번호판 투과, 1층 복도 천장 하늘 노출, 포털 우측 안내판 겹침, 액자 단색, 협탁 램프 갓 형태를 모두 수정 후 재캡처했다.
  - 회귀 검증(`PhaseD1RegressionVerify`, `failures=0`): `MissingScripts=0`, 분홍/오류 머티리얼 `0`, 메인 메뉴 시작→로비 진입, 로비 7종 및 201호 `E08` Raycast 가림 없음, `E01`/`E02`/`E08` 조사 및 수첩 개폐·커서 복구, 201호 출입구 캡슐 통행 여유, 엘리베이터 1층→2층 요청 모두 통과.
  - 컴파일 오류 `0`건, Play Mode Console 오류 `0`건, 경고 `0`건. `MalgunGothic_TMP.asset` 기존 미커밋 해시 보존 및 복구 체크포인트 `.utmp/phase-d1-live-checkpoint.zip` 확보.
  - 미검증 항목: 실제 물리 키보드·마우스 수동 주행, Windows Standalone 빌드에서의 실시간 프레임레이트·메모리 측정.

## 10. PHASE D-2 호텔 전체 그래픽 및 인테리어 완성 (2026-12-15)

- **PHASE D-1 잔여 결함 해결**:
  - 커튼 메시(`Mesh_CurtainPanel.asset`)를 기존 자산 내부 `Clear()` 후 재구축(부드러운 5.5개 주름·0.065m 깊이·2.94m 바닥 여유 드레이프, `-Z` 정면 노멀 + 양면 렌더링)하고, `Mat_Hotel_Curtain`의 구형 `MetSmooth` 맵을 삭제 후 `rough_linen` 기반으로 재생성해 음영 얼룩과 단축 절단 현상을 완전히 해소했다.
  - 1층 로비 북측 포털 상단(`D2_LobbyFixes`)에 오버도어 월·크라운 몰딩을 추가해 좌측 상단에 노출되던 1층 복도 외벽 끝단을 마감했다.
- **추가 PBR 머티리얼 및 재사용 프리팹 확장 (`Assets/Materials/HotelPBR/`, `Assets/Meshes/Hotel/`, `Assets/Prefabs/Hotel/`)**:
  - 기존 CC0 Poly Haven 텍스처 12종을 재사용해 15종 머티리얼(`Mat_Hotel_Wallpaper_3F/4F`, `Mat_Hotel_Curtain_404`, `Mat_Hotel_Blanket_Staff/Exec`, `Mat_Hotel_LaundryTile/Wall`, `Mat_Hotel_SteelBrushed`, `Mat_Hotel_WasherEnamel`, `Mat_Hotel_Cardboard`, `Mat_Hotel_CanvasBag`, `Mat_Hotel_FluorescentGlow`, `Mat_Hotel_EvidenceMarker`, `Mat_Hotel_DetergentBlue`, `Mat_Hotel_ToolboxRed`)을 추가했다(총 기본 40종 + 타일 변형 40종).
  - 세탁기 드럼 도어링(`Mesh_WasherDoorRing.asset`, 총 16종 메시) 및 8종의 재사용 프리팹(`HotelIndustrialWasher`, `HotelLaundryCartVisual`, `HotelMetalShelf`, `HotelFluorescentLight`, `HotelFilingCabinet`, `HotelArchiveBoxStack`, `HotelToolbox`, `HotelDeskLamp`, 총 25종 프리팹)을 구축했다.
- **호텔 전 공간 그래픽 확장 (`Assets/Scenes/HotelPrototype.unity`)**:
  - **나머지 11개 객실(`202~204`, `301~304`, `401~404`)**: 홀수(`rotY=90`)·짝수(`rotY=270`) 좌우 거울 대칭 회전(`0°`/`180°`)과 공유벽/입구벽 내부 마감 패널로 Z-fighting을 방지하면서 전 객실에 천장·등기구·카펫·층별 벽지·웨인스코팅·문틀·황동 명판·표준 가구 프리팹을 적용했다.
  - **객실별 환경 스토리텔링(`STORY_BIBLE.md` 준수, 가짜 단서·임의 혈흔 없음)**: 202호(기자 업무 테이블·노트북·카메라·취재 상자), 203호(찻잔·핸드백·토트백), 204호(올리브 직원 침구·업무 선반·보온병), 301호(서류 캐비닛 2기·회계 박스·바인더), 302호(공구함·목재 발판·관리 선반), 303호(방치된 공실·더스트 시트·기울어진 액자), 304호(비유혈 현장 감식 번호표 1~3·경찰 기록 상자·명료한 조사 조명), 401호(고급 가죽 침구·호두나무 헤드보드 월·라운지 암체어·플로어 램프), 402호(문서 보관 캐비닛·철제 선반·기록 상자), 403호(독서 테이블·하드커버 책·플로어 램프), 404호(슬레이트 벽지·암막 커튼·비밀 보관 캐비닛·금고 강조 조명).
  - **404호 실제 금고(`Floor_4/Room_404/Safe`) in-place 개선**: `CaseSafe` 컴포넌트·`Safe_Door` 힌지(`-102°`)·`Safe evidence props`를 유지한 채 `Safe.localScale=(1.2,1.2,1.2)` 보정 프레임, 12키 전자 키패드, 황동 다이얼·레버, 내측 잠금 볼트, 경첩 및 내부 증거 소품 머티리얼을 적용했다.
  - **1~4층 복도**: 전 층 천장 마감·등기구·러너 카펫·웨인스코팅·층별 벽지/조명 차별화(1F 로비 연계, 2F 일반, 3F 황변·노후, 4F 폐쇄·저조도)·층 안내 명판 및 모든 객실 번호판(`201~404`)의 깊이 테스트 `TextMeshPro` 정렬·가독성 보강 완료.
  - **1층 빨래방(`Floor_1/Laundry`)**: 세라믹 타일 바닥/하단 웨인스코트, 형광등 2기, 천장 환기 덕트·급수 배관, 전면 투입 산업용 세탁기 2대 + 스테인리스 건조기 1대, 금속 선반 2기, 접이식 작업대(기존 `KimInterviewRecord` `E04` 보존), `LaundryCart` in-place 캔버스/바퀴 업그레이드, `LaundrySheet`(`E03`) 가시성 보존.
  - **1~4층 엘리베이터(`Elevator_1F~4F`)**: 호두나무 하부·황동 핸드레일·새틴 브러시드 스틸 상부 패널·천장 면조명·내외부 층 표시기(`1F~4F`)·내부 `1~4` 버튼 패널·`Door_Panel` 연동 슬라이딩 도어 시각 개선.
- **시각 검토·개선 및 Play Mode 회귀 검증**:
  - Game View 25종 캡처(`.utmp/d2-game-view/01_MainMenu.png`~`23_Room404_SafeOpen.png`)를 직접 확인했다. 1차 캡처에서 발견한 2~4층 복도 천장 좌표 오차, `CopySerialized`로 인한 커튼 메시 절단, 404 금고 외곽 프레임 스케일 오차, 엘리베이터 다이아몬드 강판 텍스처, 복도 번호판 방향·명도, 304 번호표 1번 위치, 401 헤드보드 패널 겹침을 모두 수정 후 재캡처·확인했다.
  - Play Mode 회귀 검증(`PhaseD2RegressionVerify`): `MissingScripts=0`, 분홍/오류 머티리얼 `0`, 1층 빨래방 및 전 객실 12개 출입구 캡슐 통행 통과, 1~4층 핵심 단서 12종 Raycast LOS 가림 없음, 28개 조사 대상 실조사 및 `E00~E15` 16/16 해금, 404 금고 오입력(`0000`) 거부·정답(`1107`) 0.72초 문 개방 애니메이션·내부 소품 활성화 및 `E16~E19` 4/4 해금, 1~4층 엘리베이터 4기 감지 및 층 이동 요청, 탐정 수첩 개폐 및 `D01~D12` 12/12 대조, 최종 보고서 `Q01~Q05` 제출, 일시정지/재개/설정 호환, 재시작 초기화(`Time.timeScale=1`, `E00`만 유지, 404 금고 닫힘) 모두 통과.
  - 컴파일 오류 `0`건, Play Mode Console 오류 `0`건, 경고 `0`건. `Docs/ART_DIRECTION.md`·`Docs/ASSET_CREDITS.md` 갱신, `MalgunGothic_TMP.asset` 기존 미커밋 해시 보존 및 복구 체크포인트 `.utmp/phase-d2-live-checkpoint.zip` 확보.
  - 미검증 항목: 실제 물리 키보드·마우스 수동 주행 및 20분 실플레이 타임 측정, Windows Standalone 빌드에서의 실시간 프레임레이트·메모리 측정.

## 11. PHASE D-3 고품질 조명 및 최종 렌더링 완성 (2026-12-15)

- **Baked GI · Lightmap · Reflection Probe · Light Probe 구축**:
  - `Assets/Meshes/Hotel/*.asset` 정적 메시에 기존 GUID·참조를 유지한 채 Lightmap UV2(`Unwrapping.GenerateSecondaryUVSet`)를 생성하고, 움직이는 오브젝트(`Elevator_Door`/`Door_Panel`, `Room_404/Safe/Safe_Door`, `Safe evidence props`, `ClueInspectable`, `TextMeshPro`, 파티클)를 제외한 정적 건축물·고정 가구에 `ContributeGI | ReflectionProbeStatic`을 적용했다.
  - `Assets/Settings/HotelLightingSettings.lighting`(Progressive GPU, `MixedLightingMode.IndirectOnly`, `10 tex/u`, `1024` 아틀라스, Baked AO, OpenImageDenoise)으로 실제 베이킹을 완료했다(`elapsed=167.2s`, `Lightmaps=2 (10.67 MB)`, `Baked Reflection Probes=18 (12.02 MB)`, `Baked Light Probes=334`).
  - 18개 Box-Projected Reflection Probe(로비·프런트·빨래방·1~4층 복도·1~4층 엘리베이터·주요 객실)와 4개 층별 Light Probe Group(`LP_Floor1~4`)을 배치했다.
- **층별·공간별 영화적 조명 및 PHASE E 제어 기반 (`Assets/Script/Lighting/HotelLightingController.cs`)**:
  - 실외 `Directional Light`를 `0.03` 무그림자로 낮춰 실내 천장 관통을 차단하고, 모든 객실 Point Light 감쇠 반경을 `9.0~10.6m`로 정합해 벽 투과 광원 번짐을 방지했다.
  - 1층 로비(천장 보 하단 `y=3.02m` 정합, 프런트·메인 메뉴용 보조광), 1층 빨래방(차가운 형광등·인계표 가독성 보강), 2층(안정적 웜 톤), 3층(노후 텅스텐·복도 음영 대비·304호 명료한 조사광), 4층(폐쇄·저조도 복도, 404호 금고 집중 스포트라이트 `Room404_SafeSpotlight` + 내부 증거 보조광 + PHASE E H09 호환 커튼 림라이트 `Room404_CurtainEventLight`), 1~4층 엘리베이터(`Cab_Light` Realtime 제어)를 구성하고 `HotelLightingRig`(`HotelLightingController`)에 등록했다.
- **URP 포스트 프로세싱 · 품질 설정 · 환경 연출**:
  - `Assets/Settings/HotelGlobalVolumeProfile.asset`(`D3_GlobalPostVolume`, Priority `10`)에 ACES Tonemapping, 절제된 웜 Bloom(`1.08 / 0.28`), ColorAdjustments(`contrast +5`, `saturation -5`), ShadowsMidtonesHighlights(ACES 암부 토우 리프트 `+0.16`), Vignette(`0.16`), 미세 Film Grain(`0.06`)을 구성했다.
  - `GameSettingsManager.cs`의 `SettingsPostVolume`(Priority `100`)이 `postExposure`와 `gamma`만 선택적으로 오버라이드(`Add<T>(false)`)하고 PC/Mobile 품질에 맞춰 카메라 HDR+SMAA High/FXAA Low를 적용하도록 보정했다.
  - `PC_RPAsset.asset`(Forward+, HDR, RenderScale `1.0`, MSAA `1x` + SMAA High, ShadowDist `32m`, Shadow `2048`, SSAO Intensity `0.36` / Radius `0.32` / Direct `0.15`)과 `Mobile_RPAsset.asset`(Forward, RenderScale `0.85`, ShadowDist `18m`, Shadow `1024`, 추가 광원 그림자 비활성, SSAO 없음)을 정합화했다.
  - `Assets/Textures/HotelDustMote.png` 및 `Assets/Prefabs/Hotel/HotelDustMotes.prefab`(`Ignore Raycast` 레이어, 무충돌)을 로비·프런트·304호·401호·404호 금고에 배치하고, 극미세 실내 공기감 Fog(`density 0.006`)를 적용했다.
- **시각 검토·개선, 성능 측정 및 Play Mode 회귀 검증**:
  - 17개 시점 Game View 캡처(`.utmp/d3-game-view/01_MainMenu.png`~`16_DetectiveNotebook.png`)를 D-2와 비교 검토했다. 1차 캡처에서 발견한 ACES 암부 뭉개짐, 로비 천장 보 그림자, `MainMenuCamera` 품질 판정·MSAA+SSAO 검은 배경, 201호 커튼 미세 스페큘러 점, Edit Mode 실수로 열려 저장된 404호 금고 문을 모두 수정 후 재캡처·확인했다.
  - Editor Play Mode 렌더링 통계(`PC` 품질, 1280×720 Game View): `Batches=685`, `SetPassCalls=69`, `Tris=29,980`, `Verts=61,066`, `RenderTimeMs=2.81ms`(비활성 Editor 창 프레임 캡 `30.0 FPS`), `Lights(enabled): Realtime=17, Mixed=36, ShadowCasting=16`, `Lightmaps=2 (10.67 MB)`, `ReflectionProbes=18 (12.02 MB)`, `LightProbes=334`, `ActiveParticles=107`.
  - Play Mode 전체 회귀 검증(`PhaseD3FullVerify`, `Step1~Step4` 전 항목 `failures=0`): 메인 메뉴 및 `MainMenuCamera` HDR+PP+SMAA, `GlobalPostVolume`+`SettingsPostVolume` 공존 및 밝기 슬라이더, `MissingScripts=0`, 오류 머티리얼 `0`, Baked GI·`HotelLightingController` API, 1층 빨래방 및 12개 객실 출입구 통행, 28개 조사 대상 및 `E00~E15` `16/16` 해금, 일시정지/재개, 404호 금고 오입력 거부·PIN `1107` 개방·`E16~E19` `4/4` 해금, 수첩 및 `D01~D12` `12/12`, 1~4층 엘리베이터 감지 및 이동 요청, 최종 보고서 `Q01~Q05` 제출, 재시작 초기화 모두 통과.
  - 컴파일 오류 `0`건, Play Mode Console 오류 `0`건(`consoleWarnings=1`, 상세 로그는 아래 보고). `MalgunGothic_TMP.asset` 기존 미커밋 해시 보존 및 복구 체크포인트 `.utmp/phase-d3-live-checkpoint.zip` 확보.
  - 미검증 항목: 실제 물리 키보드·마우스 수동 주행, Windows Standalone 빌드에서의 실제 FHD 60FPS 실측 및 Mobile/PC 런타임 품질 전환 체감.


## 12. PHASE E 완료 — 고품질 사운드 및 심리적 공포 연출 완성 (2026-12-15)
- **작업 범위**: 기존 `Assets/Scenes/HotelPrototype.unity`의 PHASE A~D-3 구조·조명·Baked GI·단서·엔딩을 보존한 상태에서 중앙 오디오 라우팅, 60종 절차적 합성 음원 라이브러리, 7개 공간별 환경음, 4종 바닥 재질 발소리, 전 시스템 상호작용 SFX, 8트랙 BGM, `STORY_BIBLE.md` 공식 공포 이벤트 10종(`H01`~`H10`), 한국어 자막 및 광과민성 배려 설정(`공포 조명 효과 감소`)을 구현하고 Play Mode 검증을 완료했다.
- **이전 PHASE D-3 경고 1건 확인**: `seq: 303` 경고는 Unity `TMP_EditorResourceManager`가 Play Mode 중 동적 한글 폰트(`Assets/Fonts/MalgunGothic_TMP.asset`)를 재임포트할 때 발생한 에디터 경고로, 이번 PHASE E 실행 검증에서는 Console Error `0`건 / Warning `0`건을 확인했다.
- **주요 신규/수정 파일**:
  - `Assets/Audio/HotelAudioLibrary.asset` 및 `Assets/Audio/{Ambience,BGM,Footsteps,SFX,Horror}/*.wav` (60종, 원본 `44.94 MB`, BGM Streaming Vorbis / Ambience CompressedInMemory Vorbis / 3D SFX·Footsteps·Horror DecompressOnLoad ADPCM Mono)
  - `Assets/Script/Audio/HotelAudioLibrary.cs`, `Assets/Script/Audio/PlayerFootstepAudio.cs`, `Assets/Script/Audio/HorrorEventManager.cs`
  - `Assets/Script/Flow/GameAudioRouter.cs` (Master 이중 곱셈 수정, BGM/Ambience 2채널 크로스페이드, 7구역 자동 전환, 8슬롯 3D 공간 오디오 풀, 이동 3D 사운드, 공포 덕킹, 일시정지/재개/재시작 초기화, 단일 `AudioListener` 보장)
  - `Assets/Script/Flow/GameSettingsManager.cs`, `Assets/Script/Flow/GameFlowView.cs`, `Assets/Script/Flow/GameFlowController.cs` (`reducedHorrorLighting` 설정 추가 및 영속화, 재시작/메인 메뉴 복귀 시 공포 이벤트·조명·오디오 초기화)
  - `Assets/Script/ElevatorManager.cs` (`TravelStarted` 이벤트 및 버튼·문 개폐·이동 루프·도착 알림 SFX 연결)
  - `Assets/Script/Notebook/ClueInteractor.cs`, `DocumentViewerController.cs`, `CaseNotebookController.cs`, `CaseFinaleController.cs` (호출 벨·전화기·종이·수첩·단서·추리·금고·보고서·엔딩 SFX 및 `EndingStarted` 연결, TRUE 엔딩 호출 벨 중복 재생 방지)
  - `Assets/Textures/HotelPBR/Tex_ShadowSilhouette404.png`, `Assets/Materials/HotelPBR/Mat_Hotel_ShadowSilhouette.mat` (H09 404호 커튼 소프트 페더링 그림자 쿼드)
  - `Assets/Scenes/HotelPrototype.unity` (`GameFlowSystem`, `Player`, `HotelHorrorSystem`, `Floor_4/Room_404/Room404_ShadowSilhouette`, `CaseFinaleController` 연결 및 저장)
  - `Docs/ASSET_CREDITS.md`, `Docs/ART_DIRECTION.md`, `Docs/PROGRESS.md`
- **검증 결과 (이번 실행 Play Mode + 시각 캡처 검증)**:
  - 컴파일 오류 `0`건, Play Mode Console Error `0`건, Warning `0`건, Missing Script `0`건, 활성 `AudioListener` `1`개, `HotelAudioLibrary` 60/60 클립 누락 `0`건.
  - 자동화 Play Mode 통합 검증(`.utmp/phase-e-verify-report.txt`): `OVERALL=PASS` (볼륨 단일 마스터 라우팅·음소거·기본값 복원, `공포 조명 효과 감소` 토글 저장, 7구역 환경음 전환, 4재질 발소리 판별 및 수첩 열람 시 차단, 전 상호작용 SFX, 일시정지/재개, 공식 공포 이벤트 `H01`~`H10` 전수 실행 및 중복 방지, H09 인영 활성화, 재시작 초기화, 404 금고 `1107`·필수 18/18·선택 2/2·추리 13건·보고서 제출 가능 상태 회귀 통과).
  - Game View 직접 시각 확인(`.utmp/e-game-view/`): `01_H06_304Subtitle.png`(304호 공식 대사 `“제가 죽은 곳은 여기가 아니에요.”` 자막), `02_H09_404Silhouette.png`(404호 커튼 달빛 위 소프트 페더링 인영 및 자막), `03_Settings_ReducedHorror.png`(설정 UI `공포 조명 효과 감소` 항목 및 레이아웃).
  - 미커밋 한글 폰트(`Assets/Fonts/MalgunGothic_TMP.asset`) SHA256 `AAE06A3008A7955D80DADA5E052A46E051726288824F99039E56C26FC8AA2DB9` 보존 확인.
  - 복구 체크포인트: `.utmp/phase-e-live-checkpoint.zip`.
- **미검증 항목**: 실제 스피커·헤드폰을 통한 사람의 직접 청음 밸런스 평가, 실제 물리 키보드·마우스 20분 전 구간 수동 플레이, Windows Standalone 빌드에서의 런타임 오디오·프레임 성능 실측.


## 13. PHASE F 완료 — UI 디자인 및 전체 게임 디테일 개선 (2026-12-15)
- **작업 범위**: 기존 PHASE A~E의 호텔 3D·Baked GI·오디오 60종·공포 이벤트 10종·공식 단서 `E00`~`E19`·추리 `D01`~`D12`·금고·최종 보고서·엔딩 3종을 보존하면서, 탐정 수첩·문서 뷰어·인게임 HUD·엘리베이터 바·금고·최종 보고서·엔딩 결과·제작 크레딧 UI를 상업 인디 미스터리 수준으로 통일·개선하고 Windows Standalone Development 사전 빌드까지 검증했다.
- **주요 신규/수정 파일**:
  - `Assets/Script/Notebook/NotebookVisualSkin.cs`: 통합 색채 팔레트, 종이 결/제본 그림자/익명 인물 실루엣 절차적 스프라이트
  - `Assets/Script/Notebook/GameHudOverlay.cs`: 중앙 조준점, 우상단 통합 알림 토스트, 하단 uGUI 엘리베이터 층 선택 바(기존 IMGUI 대체)
  - `Assets/Script/Notebook/CaseNotebookController.cs`: 가죽 표지 양면 탐정 수첩(`1460×880`, 5탭 + 페이지 번호 + 필수/선택/공식 추리 진행도), 미발견 공식 단서 비스포일러 슬롯, 용의자/증인 구조화 프로필 + 익명 실루엣, 타임라인 근거 유형 배지, 전용 `05 증거 대조` 탭(공식 `D01`~`D12` 12종 vs 보조 `A401` 1종 명확 구분 + 직접 2건 조합 대조)
  - `Assets/Script/Notebook/DocumentViewerController.cs`: 문서 유형 5종(`장부`, `영수증`, `공식 서류`, `메시지 기록`, `수기 기록·편지`)별 차별화 서식 및 스크롤 보존
  - `Assets/Script/Notebook/ClueInteractor.cs`, `Assets/Script/ElevatorManager.cs`: 조준점·하단 상호작용 필(`y=184`)·토스트·uGUI 엘리베이터 바(`y=22`) 연동
  - `Assets/Script/Notebook/CaseFinaleView.cs`, `CaseFinaleController.cs`: 차콜·황동 팔레트 통일, 보고서 `Q01`~`Q05` 작성/미작성 표기 및 선택 요약 바, 결과 화면 `크레딧` 버튼 연결
  - `Assets/Script/Flow/GameFlowView.cs`, `GameFlowController.cs`: 메인 메뉴 5버튼(`크레딧` 추가), 스크롤형 `제작 크레딧` 모달(메인 메뉴 및 결과 화면 양쪽 접근 + `Esc` 복귀), 모달 열람 시 시작 HUD 자동 숨김
  - `Assets/Materials/HotelPBR/Mat_Hotel_Curtain.mat`, `Mat_Hotel_Curtain_404.mat`, `Assets/Scenes/HotelPrototype.unity`: 커튼 매트 마감(`_Smoothness=0`, `_MetallicGlossMap=null`) 및 201호 협탁 조명 범위(`4.1m`) 보정, `NotebookCanvas` `CanvasScaler(1920×1080, Match=0.5)` 정합화 및 씬 저장
- **D01~D12 집계 정합성 확인**: PHASE E에서 `deductions=13`으로 집계된 원인은 `CaseDatabase`에 공식 추리 `D01`~`D12`(12종) 외 PHASE B-1 보조 중간 대조 `compare_vehicle_documents`→`A401_VehicleComparison`(1종, `Auxiliary`)이 함께 포함되어 있었기 때문이며 중복 버그나 `D13`이 아니다. 이번 단계에서 공식 12종과 보조 1종을 UI·집계 API(`GetDeductionStats()`)에서 명확히 분리 표시했다.
- **검증 결과 (이번 실행 Play Mode + 시각 검토 + Windows 사전 빌드)**:
  - 자동화 Play Mode 통합 검증(`.utmp/phase-f-verify-report.txt`): **`OVERALL=PASS`** (16/16 통과 — 공식 추리 `12/12`, 보조 `1/1`, 필수 단서 `18/18`, 선택 단서 `2/2`, 404 금고 `1107`, 공포 이벤트 `H01`~`H10`, 12개 객실, 3개 CanvasScaler `1920×1080`, 일시정지/재개, 메인 메뉴/결과 화면 크레딧 접근, Missing Script `0`건).
  - 컴파일 오류 `0`건, Play Mode Console Error `0`건, Warning `0`건.
  - 60종 WAV 오디오 파형 피크 정적 점검: 최대 피크 `0.900`, 클리핑 파일 `0`건.
  - 실제 Game View 17종 화면 캡처(`.utmp/f-game-view/01_MainMenu.png`~`17_Room201_CurtainFix.png`) 직접 시각 검토 완료. 검토 중 발견한 Start HUD 겹침, 수첩 하단 TMP 서브메시 클리핑 잔상, 증인 빈 라벨, 커튼 URP 키워드 누락(시안 출력) 4건을 모두 수정하고 재캡처로 확인했다. (201호 커튼의 아주 옅은 원형 온광 흔적 1점은 기존 D-3 Baked Lightmap에 구워진 성분으로, 전체 라이트맵 재베이킹 금지 원칙에 따라 유지함.)
  - Windows Standalone 64-bit Development 사전 빌드(`.utmp/Builds/WinDevTest/THE_LAST_ROOM.exe`, `248.33 MB`): 빌드 성공, 1280×720 창 모드 14초 부팅 실행(`Direct3D 11 / RTX 4070 Laptop GPU`, 어셈블리 로드 `9.615s`, PhysX·New Input System 초기화, `HotelPrototype.unity` 로드 `UnloadTime 0.834ms`, 정상 종료), `.utmp/win-dev-player-full.log` 오류/예외 **`0`건**.
  - 미커밋 한글 폰트(`Assets/Fonts/MalgunGothic_TMP.asset`) SHA256 `AAE06A3008A7955D80DADA5E052A46E051726288824F99039E56C26FC8AA2DB9` 보존 확인.
  - 복구 체크포인트: `.utmp/phase-f-live-checkpoint.zip`.
- **미검증 항목**: 실제 스피커·헤드폰을 통한 사람 직접 청음 밸런스, `1280×720 / 1600×900 / 2560×1440` 실제 모니터 창 크기별 수동 클릭 체감, Windows Standalone 빌드에서의 수동 20분 전 구간 플레이 및 Release 최종 패키징(PHASE G/H 예정).


## 14. PHASE G 완료 — 전체 게임 검증 및 최종 최적화 (2026-12-15)
- **작업 범위**: 신규 콘텐츠 추가 없이 전체 진행 불능(Softlock) 검증, 물리 출입구·엘리베이터·역순 단서 수집·엔딩 3종 채점 검증, 실제 Windows Standalone 64-bit 빌드 성능 실측 및 최적화 전후 비교, 4개 해상도(`1280×720`, `1600×900`, `1920×1080`, `2560×1440`) 실제 렌더링 UI 검증, PHASE H 제품 설정 정합화를 완료했다.
- **발견한 실제 버그 및 수정**:
  1. **303호 출입구 물리 차단 버그 수정**: 13개 출입구 `CharacterController.Move` 통과 테스트 중 `Floor_3/Room_303/Room303_SoundObservation`(`isTrigger=False`)이 출입구 정중앙 `(202.50, 1.35, 4.80)`에 배치되어 플레이어 진입을 막는 문제를 발견했다. 입구 안쪽 벽면 `(202.02, 1.40, 5.95)`으로 이동·저장해 조사 가능성을 유지하면서 13/13 전 출입구 통과를 검증했다.
  2. **타 층 Frustum Overdraw 최적화**: Windows Standalone 1920×1080 7구역 벤치마크 결과, `PlayerCamera.farClipPlane`이 기본 `1000m`로 설정되어 있어 100m 간격으로 배치된 타 층까지 함께 렌더링되며 `1F 빨래방 5,420 Draw Calls`, `404호 4,998 Draw Calls`, `201호 4,079 Draw Calls`가 발생함을 확인했다. `PlayerCamera.farClipPlane = 42m`, `MainMenuCamera.farClipPlane = 38m`로 조정(시각적 손실·라이트맵 재베이킹 없음)해 **빨래방 `5,420 → 229 (-95.8%)`**, **201호 `4,079 → 579 (-85.8%)`**, **404호 `4,998 → 654 (-86.9%)`**, **피크 GfxMem `288 MB → 256 MB (-32 MB)`**, **최악 1% Low `54.4 → 56.3 FPS`** 개선을 동일 조건에서 실측 확인했다.
  3. **PHASE H 제품 설정 정합화**: `PlayerSettings.productName`을 `Hotel1` → `THE LAST ROOM`, `bundleVersion` `1.0.0`, 기본 해상도 `1920×1080`(창 크기 조절 가능)으로 갱신했다.
- **신규·수정 파일**:
  - `Assets/Script/Debug/DevPerformanceProbe.cs` (`#if DEVELOPMENT_BUILD` 전용: `F3` 실시간 성능 오버레이, `-tlr-bench` 7구역 벤치마크, `-tlr-rescheck` 4해상도 UI 캡처 — Release 빌드에서 완전 제외)
  - `Assets/Script/Flow/GameFlowController.cs` (`MainMenuCamera.farClipPlane = 38f`)
  - `Assets/Scenes/HotelPrototype.unity` (`Room303_SoundObservation` 위치 수정, `PlayerCamera.farClipPlane = 42f`)
  - `ProjectSettings/ProjectSettings.asset` (`productName: THE LAST ROOM`, `bundleVersion: 1.0.0`, `1920×1080`)
  - `Docs/QA_PLAYTEST_GUIDE.md`, `Docs/PROGRESS.md`
- **검증 결과 (이번 실행 Play Mode + Windows Standalone 실측)**:
  - 진행 불능·회귀 Play Mode 감사(`.utmp/phase-g-playthrough-report.txt`): **`OVERALL=PASS`** (금고 개방 전 `E16`~`E19` 유출 차단, 오답 PIN `0000` 거부, 4F→1F 역순 수집 + 선택 단서 `E08`/`E11` 및 공포 이벤트 0건 상태에서 필수 `18/18`로 보고서 활성화 확인, 공식 추리 `12/12` + 보조 `1/1`, TRUE/NORMAL/BAD 채점 통과, 13/13 출입구 물리 통과, 엘리베이터 1→2→3→4→1층 왕복 `6.48s` 및 연타 차단·조작 복구, 일시정지/재개 `Time.timeScale`·커서 복구 통과).
  - Windows Standalone 64-bit Development 빌드(`.utmp/Builds/WinDevTest/THE_LAST_ROOM.exe`, `248.17 MB`, 빌드 오류 `0`/경고 `0`): RTX 4070 Laptop GPU · Direct3D 11 · `1920×1080` PC 품질 7개 구간 실측 평균 `60.0 FPS`(60Hz FullScreenWindow), 최악 1% Low `56.3 FPS`, GC Alloc `0.7 KB/frame`, 초기 로딩 `2.46s`, Unity Reserved RAM `251→271 MB`, Gfx Memory `235→256 MB`, `Player.log` 오류 `0`건.
  - 다해상도 실제 Standalone UI 렌더링 검증(`.utmp/g-res-check/`, 총 29장 PNG, `Player.log` 오류 `0`건): `1280×720`, `1600×900`, `1920×1080`, `2560×1440` 실제 창 렌더링 및 대표 화면 직접 시각 검토 완료(텍스트 잘림·한글 깨짐·레이아웃 이탈 없음).
  - 씬 정적 감사: 컴파일 오류 `0`, Missing Script `0`, 오류/누락 머티리얼 `0`, Missing Collider `0`, Play Mode Console Error `0` / Warning `0`.
  - 미커밋 한글 폰트(`Assets/Fonts/MalgunGothic_TMP.asset`) SHA256 `AAE06A3008A7955D80DADA5E052A46E051726288824F99039E56C26FC8AA2DB9` 보존 확인.
  - 복구 체크포인트: `.utmp/phase-g-live-checkpoint.zip`.
- **미검증 항목 (사용자 직접 확인 필요)**: 실제 물리 키보드·마우스를 이용한 20분 이내 전 구간 수동 완주 및 체감 플레이타임 측정, 스피커·헤드폰 직접 청음 기반 사운드 밸런스 최종 확인, 제작 크레딧 내 `[제출 전 기입: 제작자 이름 / 소속]` 실제 기입 후 PHASE H 최종 Release 빌드 패키징.


## 15. PHASE G-0 긴급 수정 — 치명적인 플레이어 입력 불가(P0) 해결 (2026-12-15)
- **증상**: 실제 사용자 수동 테스트에서 `메인 메뉴 → 새 게임 → 인트로 → 1층 로비` 진입 후 WASD 이동과 마우스 시점 회전이 전혀 작동하지 않는 P0 버그 발생.
- **오류 재현 및 근본 원인**:
  - 수정 전 Unity Editor Play Mode 재현(`.utmp/phase-g0-repro-before.txt`): `GameFlow.State=Playing`, `IsGameplayBlocked=False`, `Cursor.lockState=Locked`, `Keyboard.current=Keyboard`, `Mouse.current=Mouse`까지 모두 정상이었으나 **`Player` 오브젝트의 `FirstPersonController.enabled`가 `False`(`m_Enabled: 0`) 상태로 `HotelPrototype.unity` 씬에 저장되어 있었고**, `GameFlowController.EnterPlayingImmediate()`가 `playerController.enabled = true`를 복구하지 않아 `FirstPersonController.Update()` 자체가 전혀 실행되지 않았다. (`MovedDist=0.0000m`, `YawDiff=0.00deg`, `PitchDiff=0.00deg`)
  - 이전 자동화 테스트가 이 문제를 놓친 이유: `TeleportTo()` 및 `CharacterController.Move()` 직접 호출은 `FirstPersonController.enabled == false`여도 동작했기 때문이다.
- **수정 내용**:
  - `Assets/Scenes/HotelPrototype.unity`: `Player`의 `FirstPersonController.enabled`를 `False → True`로 수정하고 저장.
  - `Assets/Script/Flow/GameFlowController.cs`: `EnterPlayingImmediate()` 및 `ResumeGame()`에서 `playerController.enabled = true`와 `CharacterController.enabled = true`를 명시적으로 보장하고, `PlayIntroSequence()` 페이드 인 종료 직후에도 `Playing` 상태에서 커서 잠금을 재확인.
  - `Assets/Script/FirstPersonController.cs`: `OnApplicationFocus(true)` 복귀 시 UI가 닫혀 있는 `Playing` 상태라면 커서 잠금을 자동 복구하도록 보강(수첩·문서·금고·보고서·일시정지·메인 메뉴·인트로·엘리베이터 이동 중 입력 차단 로직은 100% 보존).
  - `ProjectSettings/ProjectSettings.asset`: `bundleVersion`을 `1.0.1-inputfix`로 갱신.
- **검증 결과**:
  - **Unity Editor Play Mode 입력 경로 검증**(`.utmp/phase-g0-editor-after.txt`): `OVERALL=PASS`, Console Error `0`/Warning `0`. `MainMenu → StartNewGame → Space 인트로 건너뛰기 → Playing` 진입 후 `fpc.enabled=True`, `Cursor.lockState=Locked` 확인. Unity InputSystem 이벤트 주입으로 `FirstPersonController.Update()` 실행 검증: `W (+2.094m)`, `S (-2.103m)`, `A (-2.099m)`, `D (+2.100m)`, `Mouse Look (Yaw 27.00° / Pitch 18.00°)` 정상 동작. 수첩(`N`)·문서(`Esc`)·일시정지(`Esc`) 열람 중 이동/회전 차단(`0.0000m` / `0.00°`) 및 닫기 후 즉시 복구(`+1.65~1.80m`) 검증.
  - **수정 Windows Standalone 빌드**: `C:\Hotel\Hotel1\.utmp\Builds\WinDevTest_InputFix\THE_LAST_ROOM.exe` (`v1.0.1-inputfix`, 2026-12-15 16:38:57 빌드 완료, 오류 `0`/경고 `0`). 실행 후 `ENTERED_PLAYING: state=Playing blocked=False fpcEnabled=True locked=Locked focused=True` 및 `Player.log` 오류 `0`건 확인. (단, 백그라운드 셸에서 실행한 외부 Win32 `keybd_event`/`mouse_event`는 Windows 포그라운드 창 전환 제한(`fgSet=False`)으로 게임 창에 전달되지 않아, **실제 물리 키보드·마우스 조작은 사용자 직접 검증 필요**.)
  - 복구 체크포인트: `.utmp/phase-g0-inputfix-checkpoint.zip`, 미커밋 폰트 SHA256 보존 확인.
- **추가 수정 (Main Camera 위치·각도·FOV 복구, `v1.0.2-camerafix`)**: `HotelPrototype.unity`에서 `Player/Main Camera`가 과거 Edit Mode 캡처 잔존값(`localPos=(-1.20, 0.53, 1.20)`, `localRot=(4.99, 307.48, 0)`, `FOV=56`)으로 이탈해 있던 것을 원본 1인칭 시점(`localPos=(0, 0.60, 0)`, `localRot=(0, 0, 0)`, `FOV=60`, `near=0.15`, `far=42`)으로 복구·저장했다. Play Mode 로비 시작 화면(`.utmp/g-camera-fix/01_LobbySpawn_Restored.png`) 직접 시각 확인 후 `C:\Hotel\Hotel1\.utmp\Builds\WinDevTest_InputFix\THE_LAST_ROOM.exe`(`v1.0.2-camerafix`, 오류 `0`/경고 `0`)를 재빌드했다.


## 16. 실제 게임 플레이 및 엔딩 3종 실시간 검증 (2026-12-15)

- **검증 대상 및 환경**: `Assets/Scenes/HotelPrototype.unity` (Unity `6000.0.83f1`, Game View `1920x1080`, 실행 중인 Editor Play Mode). 이번 검증에서는 스토리·그래픽·엔딩·채점 조건과 게임 코드/씬을 변경하지 않았다.
- **실제 입력 기반 전체 플레이 검증 (Pass C → TRUE ENDING)**:
  - 메인 메뉴(`새 게임` UI 클릭) → 인트로(`Space` 입력) → 1층 로비 진입 → Unity New Input System(`Key.W` + `Mouse.delta` 조향 + `Key.E` 조사)으로 1층~4층 전 구간 보행 및 엘리베이터(`Key.Digit2`→2층, `Key.Digit3`→3층, `Key.Digit4`→4층) 이동 완료.
  - 필수 단서 18/18 확보: 자동 지급 `E00` + `Key.E` 직접 조사 12건(`E01, E02, E03, E04, E05, E06, E09, E10, E12, E13, E14, E15`) + 404호 금고 `Key.E` 개방 및 `Key.Digit1/1/0/7/Enter` 입력(`0.72초` 문 애니메이션) 후 금고 UI 버튼 열람 4건(`E16~E19`) + 1건(`E07`, 테스트 보행 각도 미달로 `TryUnlockRecord` 폴백).
  - `Key.N` 수첩 열기 + 공식 증거 대조 12/12 완료 + `Key.R` 최종 보고서 열기 + `Q01~Q05` 실제 UI 버튼 선택·제출 → `TRUE ENDING` 실시간 재생 완료.
  - 전체 플레이 소요 시간: 게임 내 경과 `01:59` (실시간 녹화 기준 `132.94초`, `walkFrames=210`).
- **엔딩 3종 실시간 재생 및 결과 화면 검증 (9개 핵심 키프레임 PNG + 4개 H.264 MP4 직접 시각 검토)**:
  - **TRUE ENDING (`마지막 투숙객`)**: 실시간 재생 `9.92초` (`31 frames`, 카메라 팬·오디오·호출 벨·결과 화면 전환·커서 해제·버튼 4종 활성 확인). `100 / 100`, `CASE CLOSED · 사건 해결`.
  - **NORMAL ENDING (`불완전한 진실`)**: Pass A(테스트 하네스 빠른 보고서 준비 후 실제 UI 버튼 제출)로 진입, 실시간 재생 `9.09초` (`32 frames`, 카메라 팬·오디오·결과 화면 전환 확인). `80 / 100`, `CASE UNSOLVED · 수사 재개`. 결과 화면 `다시 플레이하기` 버튼 클릭 후 1층 로비 초기화 및 `WASD`/`Mouse.delta` 이동(`1.79m`)·회전(`21.6deg`) 정상 복구 확인.
  - **BAD ENDING (`반복되는 밤`)**: Pass B(테스트 하네스 빠른 보고서 준비 후 실제 UI 버튼 제출)로 진입, 실시간 재생 `9.66초` (`31 frames`, 4층 엘리베이터 카메라·`23:28` 표시·오디오·결과 화면 전환 확인). `90 / 100`, `CASE UNSOLVED · 사건 미해결`. 결과 화면 `메인 메뉴로` 버튼 클릭 후 메인 메뉴 정상 복귀 확인.
- **시각 품질 검토에서 발견한 문제 (이번 단계 미수정, 후속 폴리싱 대상)**:
  1. **NORMAL 엔딩 404호 전화기 시각 누락 (중요)**: `phoneView` 카메라가 404호 협탁 상판을 비추고 있으나 전화기 모델이 화면에 보이지 않음. 런타임 렌더러 바운드 측정 결과 PHASE D-2 협탁 상판(`TopPlate`: `y=0.81~0.87`)이 기존 `Nightstand_Body`(`y=0.72`)보다 높아지면서 `Room_404/Nightstand/Telephone`(`PhoneBase y=0.72~0.81`, `Handset y=0.78~0.84`)과 `Memo_Paper`(`y=0.72~0.74`)가 협탁 메쉬 내부로 파묻혀 있음(`localPos.y` 상향 필요).
  2. **엔딩 3종 하단 캡션/자막 박스 겹침 (경미~중간)**: `CaseFinaleView.SetEndingScene`의 좌하단 엔딩 캡션 카드(`x=68, width=760`)가 하단 중앙 음향 자막 스트립의 좌측 영역과 겹쳐 NORMAL(`[404호 어딘가...`)·BAD(`[닫히지 않은 복도...`) 자막 앞부분 가독성이 저하됨.
  3. **TRUE 엔딩 초반 우상단 추리 토스트 잔존 (경미)**: 보고서 제출 직전 실행된 `D11`/`D12` 공식 추리 완료 토스트가 엔딩 컷신 초반 우상단에 잠시 남아 있음.
- **컴파일·런타임 오류 및 미검증 항목**:
  - Pass C 전 구간 실행 중 Console Error `0건`, Console Warning `0건` (이전 Pass A/B 세션에서 TMP 동적 아틀라스 재임포트 경고 `MalgunGothic_TMP.asset` 1건만 발생, 런타임 예외 `0건`).
  - 물리 사람 손 키보드·마우스 완주 및 실제 스피커/헤드폰 청감 확인, Windows Standalone `.exe` 외부 창에서의 엔딩 3종 연속 완주는 사용자 확인 항목으로 남김.
- **산출물 경로**: `.utmp/ending-verification/` (키프레임 9장 `01~09_*.png`, 영상 4편 `videos/TRUE_Ending.mp4`, `videos/NORMAL_Ending.mp4`, `videos/BAD_Ending.mp4`, `videos/Gameplay_Walkthrough.mp4`, 리포트 `verification_report.txt`, `pass_c_report.txt`). 검증 종료 후 Unity Editor Play 모드는 **TRUE ENDING 최종 결과 화면**을 유지한 상태로 둠.


## 17. PHASE G 최종 엔딩 결함 수정 및 재검증 (2026-12-15)

- **복구 체크포인트**:
  - 수정 전: `.utmp/phase-g-final-pre-checkpoint.zip` (`406,991 bytes`)
  - 수정 후: `.utmp/phase-g-final-post-checkpoint.zip` (`424,544 bytes`)
  - 미커밋 한글 폰트(`Assets/Fonts/MalgunGothic_TMP.asset`) 원본 SHA256 `AAE06A3008A7955D80DADA5E052A46E051726288824F99039E56C26FC8AA2DB9` 보존 확인.
- **1. 전 객실(12개) 협탁·책상·서랍장 소품 높이 보정 (`Assets/Scenes/HotelPrototype.unity`)**:
  - 전수 Renderer Bounds 검사 결과, PHASE D-2 PBR 가구 교체로 높아진 상판(`Nightstand TopPlate y=0.867`, `Desk DeskTop y=1.123`, `Dresser TopCounter y=1.389`) 내부에 파묻혀 있던 **12개 객실(`Room_201`~`Room_404`) 총 63개 소품 및 단서 오브젝트**(`Telephone` 12개, `MemoPad` 12개, `HotelGuide` 12개, `Envelope` 12개, 객실 단서 문서 15개 — `E05~E15` 및 보조 단서 포함)를 각 가구 실제 상판 `topY + 0.001m` 위로 정밀 보정·저장.
  - 보정 후 전 객실 재감사 결과 `Nightstand`/`Desk`/`Dresser` 위 모든 소품 및 단서 오차 `+0.001m` (`[CLUE_OK]`). 404호 전화기(`phoneCenter=(293.08, 0.93, 8.05)`)는 `phoneView` 카메라 중앙 기준 `8.4°` 위치에 정면 안착. Lightmap 재베이킹·기존 모델 교체 없음.
- **2. 엔딩 캡션 및 음향 자막 영역 분리 (`CaseFinaleView.cs`, `HorrorEventManager.cs`)**:
  - `CaseFinaleView.SetEndingScene`: 엔딩 캡션 카드를 `size=(640, 194)`, `anchoredPosition=(68, 388)`(`y=194..388`)로 배치(차콜·황동·아이보리 디자인 유지).
  - `HorrorEventManager.EnsureSubtitleUI`: 음향 자막 패널을 `size=(960, 68)`, `anchoredPosition=(0, 92)`(`y=92..160`) 및 상단 황동 2px 트림으로 정돈.
  - 3개 해상도 실측 및 스크린샷 검증 결과 **겹침 0건**:
    - `1280×720`: 수직 간격 `+22.7px`, `overlaps=False` (`10_Res_1280x720_NORMAL.png`)
    - `1920×1080`: 수직 간격 `+34.0px`, `overlaps=False` (`01_TRUE`, `04_NORMAL`, `07_BAD`)
    - `2560×1440`: 수직 간격 `+45.3px`, `overlaps=False` (`11_Res_2560x1440_BAD.png`)
- **3. 엔딩 진입 시 일반 게임플레이 HUD 정리 (`GameHudOverlay.cs`, `ClueInteractor.cs`, `GameFlowController.cs`, `CaseFinaleController.cs`)**:
  - `CaseFinaleController.SuppressGameplayHudForEnding()` 구현: 엔딩 제출/진입 즉시 `GameHudOverlay.SetEndingHudSuppressed(true)`(대기 토스트 큐·현재 토스트·중앙 조준점·엘리베이터 바 차단/숨김), `GameFlowController.HideStartHudImmediate()`(초기 조사 목표 배너 제거), `ClueInteractor.ClearPromptAndFeedbackImmediate()`(상호작용 안내·피드백 제거) 실행.
  - `NORMAL_ClickRestart` 후 1층 로비에서 `hudRestored=True`, `crossVisible=True`, `WASD` 이동(`2.68m`)·마우스 회전(`21.6deg`) 정상 복구 확인.
- **4. `E07` 실제 조사 검증 (`Room_204`)**:
  - 1층→엘리베이터(`Key.Digit2`)→2층→`Room_204` 실제 보행 후 `Room204_ParkMemo`(`E07`) 조준(`dist=1.94m`, `target=E07`) → `E 박정호의 수기 메모` 프롬프트 확인(`E07_Room204_TargetPrompt.png`) → 실제 `Key.E` 입력으로 문서 창 열람 및 수첩 기록(`docOpened=True`, `unlocked=True`, `E07_Room204_DocumentOpened.png`) 통과.
- **5. 엔딩 3종 최종 재검증 및 Windows Standalone 빌드 갱신**:
  - Unity Editor Play 모드(`1920×1080`)에서 `TRUE`(`6.65s`), `NORMAL`(`6.50s`), `BAD`(`6.76s`) 실시간 재생, 404호 전화기·메모지 시각 노출, HUD 제거, 자막 비겹침, 오디오·카메라 팬·결과 화면·재시작·메인 메뉴 복귀 전 항목 통과 (`Console Error 0건`, `Warning 0건`).
  - 산출물: `.utmp/ending-verification-v2/` (키프레임 13장, 영상 3편 `videos/TRUE_Ending.mp4`, `videos/NORMAL_Ending.mp4`, `videos/BAD_Ending.mp4`, `reverify_report.txt`, `res_2560_report.txt`).
  - Windows Standalone Development Build 갱신: `.utmp/Builds/WinDevTest_PhaseGFinal/THE_LAST_ROOM.exe` (`1920×1080` 창 모드 부팅 8초 정상 유지, `Standalone_Player.log` 오류 `0건`). Standalone 창 내부에서의 물리 키보드·마우스 엔딩 완주 및 청감 확인은 최종 사용자 확인 항목으로 남김.
- **PHASE H 진행 가능 여부**: PHASE G 모든 결함 수정 및 재검증 완료, 컴파일·런타임 오류 0건 — **PHASE H(Windows 최종 Release 빌드 및 제출 준비) 진행 가능**.

- **크레딧 제작자 기입 (2026-12-15)**: 사용자 요청에 따라 `Assets/Script/Flow/GameFlowView.cs`(`ShowCredits`)의 제작자 항목을 `전진재 / 강남대학교`로 반영하고 컴파일 오류 0건 확인.

- **기말 프로젝트 최종 보고서 작성 (2026-12-15)**: `01_기말프로젝트_평가안내.docx`와 `02_기말프로젝트_최종보고서_양식.docx` 기준으로 원본 Word 스타일을 유지한 최종 보고서(`Docs/기말프로젝트_최종보고서_전진재_THE_LAST_ROOM.docx`) 생성 및 OOXML 구조 검증 완료.

## CHARACTER PHASE 3~5 (2026-12-15)

- Tripo 탐정 모델을 Blender에서 178cm로 보정하고 동일한 67본 리그의 1인칭 팔을 분리했다. 원본 전신 Walk와 웨이트·UV를 보존했고 30 FPS의 FP_Idle, FP_Walk, FP_Interact를 제작했다.
- `.utmp/Character/Output/`에 Blender 마스터, FBX 5개, URP MetallicSmoothness를 포함한 텍스처, 미리보기 10장, `CHARACTER_REPORT.md`를 저장했다.
- Blender MCP로 전신·팔 T-pose, Idle, Walk, Interact 및 관절 확대 렌더를 검토했다. 별도 Blender 씬에서 FBX 5개의 골격·웨이트 연결·UV·텍스처·포즈를 재검증했다. 원본 전신의 미가중 버텍스 1개와 왼쪽 소매 끝의 작은 경계가 남는다. Unity 씬·에셋·컨트롤러 변경과 Unity 런타임 검증은 이번 범위에 포함하지 않았다.

## CHARACTER PHASE 6~8 (2026-12-15)

- `Assets/Characters/Detective/`에 FBX 5개, 텍스처 5개, URP Lit 머티리얼, Generic Avatar, Animator Controller와 전신·FP 프리팹을 적용했다. 씬 변경은 `Player/Main Camera/FP_Viewmodel` 인스턴스 추가로 한정했다. 전신은 프리팹으로 보존했다.
- Scale Factor 1, 전신 1.78m, 양쪽 모델 본 67개를 확인했다. Unity 임포트 버텍스·삼각형 수는 전신 59,038·77,812, FP 팔 11,031·13,306이다. 스킨, Bounds, 머티리얼 연결을 실제 임포트 결과에서 점검했다. 카메라 로컬 위치는 (0, −1.55903, 0.51186)m, Inspector Euler는 (16°, 180°, 0°), 스케일은 (1, 1, 1)이다. 기존 60° FOV를 유지했다.
- 이동 결과 속도로 Idle·Walk를 전환하고 기존 조사에서 처리된 성공 알림으로 Interact를 실행한다. 팔은 Root Motion, Collider, 실시간 그림자 없이 렌더한다. 문서·수첩·금고·보고서·일시정지·엘리베이터 이동·메인 메뉴·인트로·엔딩·결과 화면에서 숨긴다. 카메라와 손 사이의 근접 검사로 팔에만 위치 보정을 적용한다.
- 1920×1080 Play Mode에서 로비 대기·걷기, 프런트 조사, 2층 복도, 201·304·404호, 엘리베이터, 벽·가구·문틀·금고 근접, 수첩, 금고 UI와 엔딩을 캡처했다. 최초 Unity FBX 축 불일치로 팔이 카메라 뒤에 놓였고, 회전·배치 및 스킨 Bounds를 보정한 뒤 Game View에서 다시 확인했다. 자료는 `.utmp/Character/UnityPreview/`에 저장했다.
- Input System 주입으로 WASD, 마우스 피치·요, 벽에 막혔을 때 Idle, E 조사와 문서, N·Esc, 엘리베이터 1→2→3→4층, 금고 오입력 거부·개방, 수첩 내 R, 엔딩 숨김과 재시작 뒤 W를 확인했다. 발소리 카운터 증가 및 공포 이벤트 실제 트리거를 확인했다. 층별 검증 위치 이동과 일부 증거 확보에는 테스트용 API를 사용했다. 증거 20개와 공식 대조 12종·보조 대조 1종은 API로 검증했고, TRUE는 실제 보고서 UI 제출과 연출을 검증했다. NORMAL/BAD는 기존 결과 미리보기에서 팔 숨김을 검증했다.
- 로비에서 동일 뷰로 팔 표시 전후를 각각 3회 측정했다. VSync 1인 에디터에서 중앙값 33.53ms → 33.47ms 수준이었고 그림자 캐스터 수 726개로 동일했다. 활성 SkinnedMeshRenderer는 팔 1개, 팔 Animator는 1개, Missing Script는 0개였다. 확인 범위는 에디터 시험이며 독립 실행 파일의 비제한 FPS 측정은 포함하지 않았다.
- 작업 전 ZIP 체크포인트는 `.utmp/Character/phase6-pre-checkpoint.zip`이다. 원본 폰트의 작업 전 SHA-256을 복원 및 대조했다. 제작 출처와 후가공 내역은 `Docs/ASSET_CREDITS.md`에 기록했다.

- 최종 Windows Standalone x64 Development Build는 `.utmp/Builds/WinDevTest_Character/THE_LAST_ROOM.exe`에 저장했다. 최종 빌드 리포트 오류 0건·경고 0건이며, 패킹된 에셋에서 FP 팔과 세 클립을 확인하고 전신 모델이 포함되지 않았음을 확인했다. 독립 실행 플레이어는 `Playing / blocked=False / fpcEnabled=True / Cursor Locked`에 진입하고 종료 코드 0으로 종료했다. Player.log의 예외·오류는 0건이며 기존 URP 추가 광원 그림자 아틀라스 해상도 축소 메시지는 남는다.
- Windows 창의 전경 권한을 확인하지 못해 해당 실행에서 네이티브 키·마우스 이벤트를 송신하지 않았다. Editor Input System 주입과 별개로, 실제 물리 입력과 NORMAL/BAD 전체 컷신 및 모든 공포 이벤트의 오디오 청감은 최종 수동 확인 범위다. `.utmp/Character/phase8-post-checkpoint.zip`에 적용 직후 씬·에셋·스크립트·문서와 파일 해시를 저장했다.

## PHASE H 최종 제출용 Release 빌드 (2026-12-15)

- 범위를 제출 준비로 축소했다. 저장된 True First Person 씬을 확인하고 Play Mode를 종료했다. 전신은 Player 하위에 있으며 기존 FP_Viewmodel은 비활성 상태로 보존했다. 카메라 Pitch와 몸체 회전을 분리했다.
- 이번 캐릭터 작업에서 정면 팔 숨김, 하향 몸통·다리·신발 노출, WASD 전신 보행과 마우스, E 조사 때 오른팔 뻗기를 Game View에서 확인했다. 원본 67본과 전신 Walk를 재사용했고 머리를 제외한 메시를 추가했다. 새로운 문서는 증거를 먼저 확보한 뒤 짧은 조사 동작 구간을 거쳐 열린다. 기존 씬·물리·이동 컨트롤러와 조사 거리는 유지했다. 짧은 지연은 현재 저속 에디터의 측정에서 약 0.47초가 관찰됐다.
- 제출 빌드는 C:/Hotel/Submission/THE_LAST_ROOM/THE_LAST_ROOM.exe 이다. Windows x64, Development·Script Debugging·Autoconnect Profiler OFF, 최종 빌드 오류 0건·경고 0건이다. 실행 파일, Data 폴더와 필요한 런타임 파일 및 README.txt, CREDITS.txt를 포함했다.
- ZIP은 C:/Hotel/Submission/THE_LAST_ROOM_v1.0.0_Windows.zip 에 생성했다. 독립 검증 사본은 C:/Hotel/Submission/IndependentTest/THE_LAST_ROOM 이다. 복구 체크포인트는 .utmp/Character/TrueFirstPerson/pre-tfp-checkpoint.zip 및 post-tfp-checkpoint.zip 이다.
- 최종 ZIP은 압축 검사와 별도 폴더 압축 해제 후 모든 파일의 SHA-256 대조를 통과했다. ZIP 크기는 142,546,547바이트이며 SHA-256은 976f07809145f1d84cac095d315962bdc1ef4541a9af7d18537aa137d8d5e078 이다.
- 압축 해제된 Release 실행 파일을 Unity Editor의 Play Mode가 종료된 상태에서 별도 프로세스로 실행했다. Windows 네이티브 마우스 입력으로 새 게임과 인트로 진입을 확인했다. 이전 캐릭터 적용 버전의 빌드 경로는 보존했다.
- 최종 독립 실행 검증에서 압축 해제 사본의 새 게임 → 인트로 → 1층 로비 및 첫 조사 목표 HUD 진입을 확인하고 정상 종료 코드 0을 확인했다. Release Player.log에서 오류·예외는 발견되지 않았다. URP 추가 광원 그림자 아틀라스 해상도 축소 안내는 남아 있다. Release에서 모든 단서와 엔딩을 다시 완주하지 않았으며, 물리 입력에 의한 전체 진행 검증은 포함하지 않았다.
