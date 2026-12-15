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
