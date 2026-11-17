---
trigger: always_on
description: THE LAST ROOM 공식 스토리 명세서(Docs/STORY_BIBLE.md) 최상위 참조 및 서사 보호 규칙
---

# THE LAST ROOM — Story Bible Reference Rule

1. **최상위 기준 문서**: `Docs/STORY_BIBLE.md` (`TLR-STORY-001`, v1.0)를 THE LAST ROOM의 최상위 공식 스토리 명세서로 참조한다.
2. **서사 변경 금지**: 사용자 명시적 승인 없이 등장인물(`P_DETECTIVE`, `V_YOON`, `S_HAN`, `S_PARK`, `S_CHOI`, `S_LEE`, `W_KIM`, `W_OH`, `W_JUNG`), 범인(`S_HAN`), 동기, 사건 타임라인, 단서 ID(`E00`~`E19`), 추리 그래프(`D01`~`D12`), 객실 용도, 404호 금고 PIN(`1107`), 최종 추리 5문항(`Q01`~`Q05`), 엔딩 3종(`END_TRUE`/`END_NORMAL`/`END_BAD`)을 변경·삭제·추가하지 않는다.
3. **작업 전 확인**: 스토리·단서·UI·연출 관련 작업 시작 전 반드시 `Docs/STORY_BIBLE.md` 해당 절과 `Docs/PROGRESS.md`를 먼저 확인한다.
4. **스포일러 차단**: 제작자 전용 진실(5절) 및 정답 해설을 초반 UI, 힌트, 인물 프로필, 코드 자동 해설로 먼저 노출하지 않으며 플레이어가 확보한 증거만 표시한다.
5. **기존 씬·조작 보존**: 기존 Unity 씬(`Assets/Scenes/HotelPrototype.unity`), 1인칭 조작(`FirstPersonController`), New Input System(`activeInputHandler: 1`), 엘리베이터(`ElevatorManager`), 객실 배치·호수를 임의로 파괴하거나 재구축하지 않는다.
