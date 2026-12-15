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
