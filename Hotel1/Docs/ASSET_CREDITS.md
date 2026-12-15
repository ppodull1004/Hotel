# THE LAST ROOM — Asset Credits & Licenses

이 문서는 **THE LAST ROOM**에서 사용한 외부 그래픽 에셋의 출처, 제작자, 라이선스 및 프로젝트 내 사용 위치를 기록한다. 모든 외부 텍스처는 별도 계정·유료 결제 없이 이용 가능한 **CC0 (Public Domain)** 라이선스 에셋이다.

## 1. Poly Haven PBR 텍스처 (CC0 1.0 Universal)

| 에셋 ID | 해상도 | 맵 구성 | 제작자 | 라이선스 | 출처 URL | 사용 위치 |
|---|---|---|---|---|---|---|
| `quatrefoil_jacquard_fabric` | 2K | Diffuse, Normal, Rough | colormass, Rico Cilliers | CC0 | https://polyhaven.com/a/quatrefoil_jacquard_fabric | 1층 로비·201호 변색된 호텔 벽지 (`Mat_Hotel_Wallpaper`, `Mat_Hotel_Wallpaper_Lobby`) |
| `beige_wall_001` | 2K | Diffuse, Normal, Rough, AO | Dimitrios Savva, Rico Cilliers | CC0 | https://polyhaven.com/a/beige_wall_001 | 도장된 벽면·천장 석고·3~4층 변색 벽지·빨래방 벽면·새틴 브러시드 스틸·세탁기 에나멜 (`Mat_Hotel_PaintedWall`, `Mat_Hotel_Ceiling`, `Mat_Hotel_Wallpaper_3F/4F`, `Mat_Hotel_LaundryWall`, `Mat_Hotel_SteelBrushed`, `Mat_Hotel_WasherEnamel`) |
| `dirty_carpet` | 2K | Diffuse, Normal, Rough, AO | Rohit Seervi | CC0 | https://polyhaven.com/a/dirty_carpet | 201호 객실 카펫 및 로비 러너 카펫 (`Mat_Hotel_Carpet`, `Mat_Hotel_LobbyRunner`) |
| `granite_tile_02` | 2K | Diffuse, Normal, Rough, AO | Charlotte Baglioni | CC0 | https://polyhaven.com/a/granite_tile_02 | 1층 로비 바닥 타일 및 프런트 상판 (`Mat_Hotel_LobbyTile`, `Mat_Hotel_CounterStone`) |
| `american_walnut_veneer` | 2K | Diffuse, Normal, Rough, AO | Jenelle van Heerden | CC0 | https://polyhaven.com/a/american_walnut_veneer | 프런트 데스크·침대·협탁·서랍장·책상·몰딩·문틀 (`Mat_Hotel_WoodDark`) |
| `brown_planks_05` | 1K | Diffuse, Normal, Rough, AO | Rob Tuytel | CC0 | https://polyhaven.com/a/brown_planks_05 | 목재 바닥·트림 보강 (`Mat_Hotel_WoodFloor`) |
| `ash_veneer` | 1K | Diffuse, Normal, Rough, AO | Jenelle van Heerden | CC0 | https://polyhaven.com/a/ash_veneer | 밝은 목재 가구·액자 포인트 (`Mat_Hotel_WoodLight`) |
| `rough_linen` | 1K | Diffuse, Normal, Rough, AO | colormass, Rico Cilliers | CC0 | https://polyhaven.com/a/rough_linen | 침구 시트·베개·커튼(전 객실 및 404호 암막)·직원 침구·세탁 카트 캔버스·오래된 종이 (`Mat_Hotel_BeddingLinen`, `Mat_Hotel_Curtain`, `Mat_Hotel_Curtain_404`, `Mat_Hotel_Blanket_Staff`, `Mat_Hotel_CanvasBag`, `Mat_Hotel_OldPaper`) |
| `poly_wool_herringbone` | 1K | Diffuse, Normal, Rough, AO | colormass, Rico Cilliers | CC0 | https://polyhaven.com/a/poly_wool_herringbone | 이불·암막 커튼 직물 (`Mat_Hotel_Blanket`, `Mat_Hotel_Curtain`) |
| `brown_leather` | 1K | Diffuse, Normal, Rough, AO | Rob Tuytel | CC0 | https://polyhaven.com/a/brown_leather | 로비 소파·암체어·의자 좌석·가죽 장부 표지 (`Mat_Hotel_Leather`, `Mat_Hotel_BookCover`) |
| `metal_plate_02` | 1K | Diffuse, Normal, Rough, AO | Rob Tuytel | CC0 | https://polyhaven.com/a/metal_plate_02 | 변색된 금속·금고·캐리어·서류함 (`Mat_Hotel_MetalTarnished`) |
| `metal_plate` | 1K | Diffuse, Normal, Rough, AO | Rob Tuytel | CC0 | https://polyhaven.com/a/metal_plate | 오래된 황동(호출 벨·손잡이·커튼봉·열쇠함·등기구) (`Mat_Hotel_Brass`) |

## 2. 프로젝트 자체 생성 3D 메시 및 머티리얼
- `Assets/Meshes/Hotel/*.asset`: 프로젝트 내에서 직접 생성한 베벨·곡면·주름·몰딩·세탁기 도어링 프로파일 3D 메시 16종(침대·베개·이불·주름 커튼·의자·전화기·호출 벨·금고·캐리어·조명기구·문틀·몰딩·산업용 세탁기 드럼 링 등).
- `Assets/Prefabs/Hotel/*.prefab`: 재사용 가능한 시각 전용 호텔 프리팹 25종(D-1 17종 + D-2 8종: `HotelIndustrialWasher`, `HotelLaundryCartVisual`, `HotelMetalShelf`, `HotelFluorescentLight`, `HotelFilingCabinet`, `HotelArchiveBoxStack`, `HotelToolbox`, `HotelDeskLamp`).
- `Assets/Textures/PBR/_URP_Maps/*_MetSmooth.png`: 위 CC0 Roughness 텍스처를 Unity URP Lit `MetallicGlossMap`(Alpha = `1 - Roughness`) 규격으로 변환하여 생성한 파생 텍스처.


## 3. PHASE E 사운드 및 심리적 공포 연출 에셋 (프로젝트 자체 절차적 합성 음원)
외부 유료/미인증 다운로드에 의존하지 않고, Unity 프로젝트 내부 DSP 합성 파이프라인으로 제작한 오리지널 WAV 음원 60종(원본 총 `44.94 MB`, 런타임 Vorbis/ADPCM 압축 임포트 적용) 및 H09 커튼 그림자 텍스처 1종이다.

| 분류 | 경로 | 수량 | Unity 임포트 설정 | 용도 |
|---|---|---|---|---|
| 공간별 환경음 | `Assets/Audio/Ambience/AMB_*.wav` | 7 | `CompressedInMemory` / Vorbis (Q=0.65) | 1층 로비·빨래방·2/3/4층·404호·엘리베이터 대기 환경음 루프 |
| BGM & 긴장 레이어 | `Assets/Audio/BGM/BGM_*.wav` | 8 | `Streaming` / Vorbis (Q=0.68) | 메인 메뉴·인트로·탐색·긴장·보고서·TRUE/NORMAL/BAD 엔딩 음악 |
| 재질별 발소리 | `Assets/Audio/Footsteps/FS_*.wav` | 12 | `DecompressOnLoad` / ADPCM / Mono | 카펫·화강석/타일·목재·금속 4종 × 3변형 발소리 |
| 상호작용·UI·금고·엘리베이터 SFX | `Assets/Audio/SFX/SFX_*.wav` | 23 | `DecompressOnLoad` / ADPCM / Mono | 호출 벨·전화기·종이·수첩·단서·추리·UI·엘리베이터·금고·보고서 효과음 |
| 공식 공포 이벤트(H01~H10) | `Assets/Audio/Horror/HRR_*.wav` | 10 | `DecompressOnLoad` / ADPCM / Mono | 세탁 카트·열쇠·노크·서류·304호 전화/잡음·복도 끌림·403 벽 충격·404 인영·등 뒤 발소리 |
| H09 커튼 그림자 텍스처 | `Assets/Textures/HotelPBR/Tex_ShadowSilhouette404.png` | 1 | RGBA32 Soft-Feathered Alpha | 404호 커튼 인영(`Room404_ShadowSilhouette`) 전용 페더링 실루엣 텍스처 |


## 4. PHASE F UI 절차적 그래픽 및 크레딧 정합성
- `Assets/Script/Notebook/NotebookVisualSkin.cs`: 탐정 수첩 종이 결, 제본 중앙 그림자, 용의자·증인 익명 실루엣 초상화를 런타임 절차적 텍스처로 생성(외부 인물 사진 및 미인증 이미지 미사용).
- 메인 메뉴 및 엔딩 결과 화면의 `제작 크레딧` UI(`GameFlowView.ShowCredits`)에 위 Poly Haven CC0 텍스처 12종 원제작자·URL, 자체 제작 3D 메시 16종·프리팹 25종, 자체 합성 오리지널 WAV 60종, AI 개발 도구 활용 내역을 반영함. 제작자 성명·소속 항목은 제출 전 직접 기입하도록 `[제출 전 기입: 제작자 이름 / 소속]`으로 표기함.

## 5. CHARACTER PHASE 3~8 탐정 캐릭터 (Tripo AI 및 후가공)

- Tripo AI에서 기본 탐정 전신 모델을 생성하고 자동 리깅, PBR 텍스처 및 제자리 Walk를 내보냈다. 원본 FBX와 텍스처는 `.utmp/Character/Source/`에 보존했다.
- Blender와 Codex CLI 및 MCP로 원본 T-pose, 67개 본과 스킨 웨이트를 검사하고 신장을 178cm로 보정했다. 동일 리그를 사용하는 1인칭 팔을 분리하고 `FP_Idle`, `FP_Walk`, `FP_Interact`를 제작했다. `FP_Walk`에는 원본 Walk의 좌우 팔 스윙 타이밍을 활용했다. 원본 전신 Walk는 Blender 마스터에 별도로 보존했다.
- 원본 BaseColor 4K, Normal 1K, Metallic·Roughness 2K를 사용했다. Blender 후가공 과정에서 URP Lit용 2K MetallicSmoothness 맵을 만들었다. R 채널은 원본 Metallic, A 채널은 1 − Roughness다.
- Unity에는 `Assets/Characters/Detective/`의 FBX, 텍스처, URP Lit 머티리얼, Generic Avatar, Animator Controller 및 뷰모델 프리팹을 적용했다. 전신 프리팹은 보존용이며, 호텔 씬에는 1인칭 팔 프리팹만 인스턴스로 배치했다. `Detective_Master.blend` 원본은 `.utmp/Character/Output/`에 보존했다.
