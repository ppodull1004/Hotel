# THE LAST ROOM — Official Art Direction

- 기준 버전: PHASE D-3 (2026-12-15)
- 적용 대상: `Assets/Scenes/HotelPrototype.unity` (전 4개 층 조명·Baked GI Lightmap·Reflection Probe·Light Probe·URP 포스트 프로세싱·먼지 파티클·PHASE E 제어용 광원 리깅 완료)
- 렌더 파이프라인: Unity `6000.0.83f1`, URP `17.0.4` (`PC_RPAsset.asset` Forward+ / `Mobile_RPAsset.asset` Forward)

## 1. 시각 콘셉트
- **시대와 장소**: 2000~2010년대 한국의 오래된 중소형 호텔(해원호텔). 영업 중단 후 **10년간 방치된 공간**.
- **사실주의 기준**: 카툰·로우폴리·복셀·과도한 네온·과장된 공포 표현을 배제하고, 현실적인 건축 비율·실제 목재/직물/석재/황동 PBR 재질·자연스러운 먼지와 변색으로 심리적 긴장감을 조성한다.
- **가시성 원칙**: 무조건 어둡게 만들어 단서가 안 보이게 하지 않는다. 조사 대상(서류·장부·열쇠함·전화기·금고)은 국소 따뜻한 조명과 명도 대비로 자연스럽게 식별되도록 한다.

## 2. 컬러 팔레트 및 재질 언어
| 영역 | 기본 색조 | 재질 방향 |
|---|---|---|
| 벽면·벽지 | 저채도 아이보리·변색된 웜 베이지·바랜 짙은 올리브/토프 | 자카드/다마스크 패턴 벽지(`2K`), 하단 짙은 호두나무 웨인스코팅·걸레받이·몰딩 |
| 바닥 | 낡은 짙은 버건디/차콜 카펫(객실), 어두운 화강석·세라믹 타일(로비) | 실제 PBR 노멀·거칠기(URP Smoothness 변환)·AO 적용 |
| 목재 가구 | 짙은 호두나무(프런트·침대·서랍장·책상), 중간 톤 오크/애쉬(트림·액자) | 베벨 모서리, 프레임·서랍 분할, 황동 손잡이 |
| 직물 | 바랜 미색 린넨(침구·베개), 무거운 짙은 갈색/버건디 암막 직물(커튼) | 굴곡진 베개·이불 드레이프, 연속 곡면 주름 커튼 + 황동 레일 |
| 금속·유리 | 변색된 황동(벨·손잡이·명판·조명 림), 무광 짙은 강철(금고·캐리어), 반투명 유리(입구·천장 등) | 물리 기반 Metallic/Smoothness 대비 |
| 종이·서류 | 누렇게 바랜 아이보리 종이, 짙은 가죽 장정(장부·안내문) | 장식용 소품과 실제 조사 단서(`E00`~`E19`)의 시각적 위계 유지 |

## 3. 조명 및 분위기 기준 (PHASE D-3 최종 렌더링 확정)
- **Baked GI + Mixed Indirect**: Progressive GPU Lightmapper(`HotelLightingSettings.lighting`, `MixedLightingMode.IndirectOnly`, `10 tex/u`, `2×1024` Lightmap, OpenImageDenoise, Baked AO)로 정적 건축물·고정 가구의 간접광 바운스를 베이킹하고, 334개 Light Probe로 동적 오브젝트(플레이어·금고 문·엘리베이터 문·단서)에 간접광을 전달한다.
- **Box-Projected Reflection Probe**: 18개 Baked Reflection Probe(로비·프런트·빨래방·1~4층 복도·1~4층 엘리베이터·주요 객실)를 배치해 화강석·황동·새틴 브러시드 스틸·세탁기·404호 금고의 실내 반사를 구현한다.
- **포스트 프로세싱 (`HotelGlobalVolumeProfile.asset`, Priority 10)**: ACES Tonemapping, 절제된 웜 Bloom(`threshold 1.08`, `intensity 0.28`), Contrast `+5` / Saturation `-5`, Shadows/Midtones/Highlights(ACES 암부 토우 리프트 `+0.16`으로 암부 뭉개짐 방지), Vignette `0.16`, 미세 Film Grain `0.06`. `postExposure`와 `gamma`는 `GameSettingsManager`의 `SettingsPostVolume`(Priority 100)에만 위임해 사용자 밝기 설정과 충돌을 완전히 차단했다.
- **공간별 색온도 및 환경 연출**: 1F 로비(따뜻한 텅스텐·천장 보 하단 광원 정합), 1F 빨래방(차가운 형광등·금속 반사), 2F(안정적 웜 호텔 톤), 3F(노후 텅스텐·복도 음영 대비·304호 명료한 조사광), 4F(저조도 폐쇄 구역·404호 금고 스포트라이트 + H09 커튼 림라이트), 미세 먼지 파티클(`HotelDustMotes.prefab`, `Ignore Raycast`) 및 극미세 실내 공기감 Fog(`density 0.006`).
- **PHASE E 제어용 광원 리깅 (`HotelLightingController`)**: 정적 `Mixed` 광원과 별도로 `Realtime` 제어 광원(`Lobby_FrontDesk`, `Laundry_Main`, `Corridor_1F~4F`, `Elevator_1F~4F`, `Room_304`, `Room_404_Overhead`, `Room404_SafeSpotlight`, `Room404_CurtainEventLight`)을 분리·등록해 PHASE E 공포 이벤트 및 깜빡임·암전 연출과 즉시 호환된다.

## 4. 모델링 및 텍스처 해상도 정책
- 주요 건축 표면(벽지·타일·카펫·대형 목재)은 **2K**, 소형 가구·직물·금속·소품은 **1K** 텍스처로 제한한다(불필요한 4K 남용 금지).
- 모든 재사용 프리팹(`Assets/Prefabs/Hotel/`)은 시각 전용 구조와 상호작용 오브젝트(`ClueInspectable`)를 분리해 기존 단서 ID·Collider·Raycast를 100% 보존한다.

## 5. 층별·공간별 시각 차별화 (PHASE D-2 확정)
- **1층 공용부·빨래방**: 로비와 연속된 버건디 러너 카펫 및 화강석 타일, 빨래방은 청백색 형광등·하단 세라믹 타일 웨인스코트·상업용 전면 투입 세탁기/건조기·금속 선반·천장 환기 덕트 및 배관으로 실용 업무 공간 표현.
- **2층 일반 객실층**: 따뜻한 텅스텐 조명(`Mat_Hotel_Wallpaper`) 기반 표준 객실(201)·기자 업무 공간(202)·투숙객 생활 흔적(203)·야간 직원 휴게실(204).
- **3층 노후·운영층**: 변색·황변된 벽지(`Mat_Hotel_Wallpaper_3F`)와 낮은 조도로 운영실(301)·시설 점검실(302)·장기 방치 공실(303)·경찰 현장 기록이 남은 304호(비유혈·번호표 소품만 배치)를 구분.
- **4층 폐쇄 구역**: 채도가 크게 낮아진 슬레이트 올리브/토프 벽지(`Mat_Hotel_Wallpaper_4F`)와 차가운 저조도 조명, 소유주 전용실(401)·문서 보관실(402)·정돈된 독서 공간(403)·어두운 암막 커튼과 실제 금고(`CaseSafe`)에 시선이 집중되는 404호로 마무리.
- **엘리베이터(1~4층 공통)**: 호두나무 하부 패널·황동 핸드레일·새틴 브러시드 스틸 상부 패널·천장 면조명·내외부 층 표시기(`1F~4F`)·내부 1~4층 버튼 패널 적용.
