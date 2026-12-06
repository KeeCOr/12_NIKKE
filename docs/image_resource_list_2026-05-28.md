# SquadVsMonster 이미지 리소스 목록

## 목적
- 예시 이미지의 어두운 SF 전장/HUD 분위기를 현재 Unity 프로젝트에 적용하기 위한 1차 이미지 리소스 세트.
- 기존 캐릭터, 보스, 미니언 원화는 유지하고 UI 프레임, 스킬 아이콘, 전장 오브젝트를 보강한다.

## 생성 완료 리소스

| 구분 | 파일 | 용도 | 상태 |
| --- | --- | --- | --- |
| HUD/UI 아틀라스 | `Assets/Sprites/UI/Generated/ui_hud_atlas_v1.png` | 보스 HP바, 스쿼드 카드, 상태 패널, 미니맵 프레임, 버튼 프레임, 장식 라인 | 생성 완료 |
| 스킬/상태 아이콘 아틀라스 | `Assets/Sprites/UI/Generated/skill_status_icons_atlas_v1.png` | 폭격, EMP, 중력장, 화염 폭풍, 잠금, 방어, 탄약, 재장전, 약점, 타이머 등 24종 아이콘 | 생성 완료 |
| 버튼/프레임 아틀라스 | `Assets/Sprites/UI/Generated/button_frame_atlas_v1.png` | 명령 버튼, 토글 버튼, 원형 스킬 버튼, 사각 아이콘 프레임, HP/진행바, 정보 패널, 코너 브래킷 | 생성 완료 |
| 전투 피드백 VFX 아틀라스 | `Assets/Sprites/UI/Generated/combat_feedback_vfx_atlas_v1.png` | 약점 명중, 치명타, 사정거리 밖, 재장전, EMP, 중력장, 화염, 쉴드 히트, 광폭화 경고, 탄착 VFX | 생성 완료, 투명 PNG |
| 캐릭터/보스 초상 | `Assets/Sprites/UI/Generated/Portraits/` | 하단 스쿼드 카드용 5인 초상화와 상단 보스 HUD용 보스 초상 | 생성 완료 |
| 전장 오브젝트 아틀라스 | `Assets/Sprites/Object/Generated/battlefield_props_atlas_v1.png` | 금속 바리케이드, 콘크리트 엄폐물, 보급 상자, 기술 파일런, 바닥 패널, 균열/탄흔/파편 데칼 | 생성 완료, 투명 PNG |
| 전장 오브젝트 원본 | `Assets/Sprites/Object/Generated/battlefield_props_atlas_v1_chromakey.png` | 투명 처리 전 원본 보관 | 생성 완료 |

## 게임 적용 리소스

| 구분 | 적용 위치 | 내용 |
| --- | --- | --- |
| HUD 프레임 | `Assets/Scenes/Game.unity` | 보스 HP 패널, 방벽 HP 패널, 웨이브 패널, 폭격 패널 배경에 생성 UI 프레임 적용 |
| 스쿼드 카드 | `Assets/Scenes/Game.unity` | Alpha~Echo 하단 카드 배경을 캐릭터 컬러별 생성 프레임으로 교체 |
| 스킬 버튼 | `Assets/Scenes/Game.unity` | 폭격 버튼에 원형 프레임과 공습 아이콘 적용 |
| 보스 파츠 UI | `Assets/Scenes/Game.unity` | HEAD, ARM, LEG, CHEST, CORE 표시 타일에 생성 아이콘 추가 |
| 전술 상태 UI | `Assets/Scenes/Game.unity` | 우측에 DEFENSE, AUTO AIM, SPEED 상태 스택 추가 |
| 미니맵 UI | `Assets/Scenes/Game.unity` | 우측 하단에 생성 미니맵 프레임과 아군/적 마커 추가 |
| 전장 오브젝트 | `Assets/Scenes/Game.unity` | 바리케이드, 로드블록, 보급 상자, 파일런, 바닥 패널, 균열/탄착 장식 적용 |
| 버튼/프레임 강화 | `Assets/Scenes/Game.unity`, `Assets/Scenes/Result.unity` | 전용 버튼/프레임 슬라이스 51개를 추가하고 폭격 버튼, 상태 패널, HP바, 결과 화면 버튼에 적용 |
| 캐릭터 카드 초상/상태 | `Assets/Scenes/Game.unity` | Alpha~Echo 카드에 초상화, 무기 아이콘, 상태 태그를 추가 |
| 보스 HUD 강화 | `Assets/Scenes/Game.unity` | 보스 초상 프레임과 광폭화 경고 VFX를 상단 보스 HUD에 추가 |
| 스킬바 확장 | `Assets/Scenes/Game.unity` | AIR, EMP, GRAV, LOCK 4칸 스킬바와 쿨타임/잠금 시각 상태를 추가 |
| 전투 피드백 HUD | `Assets/Scenes/Game.unity` | 약점, 치명타, 사정거리 밖, 쉴드 히트 피드백 배지를 추가 |

## 적용 도구
- `SquadVsMonster/Apply Generated Visuals` 메뉴로 생성 이미지 리소스를 현재 Game 씬에 다시 적용할 수 있다.
- 배치 실행 메서드 `GeneratedVisualApplicator.ApplyGeneratedVisualsCLI`도 제공한다.
- 버튼/프레임 전용 슬라이스는 `Assets/Sprites/UI/Generated/ButtonSlices/`에 보관한다.
- 캐릭터/보스 초상은 `Assets/Sprites/UI/Generated/Portraits/`에 보관한다.
- 전투 피드백 VFX 슬라이스는 `Assets/Sprites/UI/Generated/VfxSlices/`에 보관한다.

## 권장 후속 리소스
- UI 슬라이스용 개별 스프라이트: 위 아틀라스에서 보스 HP 프레임, 카드 프레임, 버튼 프레임을 개별 PNG로 분리.
- 캐릭터 초상화 카드: 하단 스쿼드 카드에 들어갈 5인 초상화 전용 컷.
- 보스 파츠 아이콘: HEAD, ARM, LEG, CHEST, CORE 등 현재 텍스트 기반 파츠 표시를 아이콘화.
- 전투 VFX 시트: 총구 화염, 탄착, 폭발, EMP 링, 쉴드 히트 이펙트.
- 미니맵 마커: 아군, 적, 보스, 방어선, 위험 구역용 작은 마커.

## 생성 프롬프트 방향
- 특정 게임이나 브랜드를 모방하지 않는 오리지널 어두운 SF 전술 슈터 톤.
- 컬러 포인트는 cyan, amber, red, purple, green을 역할별로 분리.
- UI 요소에는 읽을 수 있는 글자, 숫자, 로고를 넣지 않는다.
- 전장 오브젝트는 Unity 2D 배치가 쉽도록 개별 요소 간 패딩을 확보한다.


## 2026-11-07 · 전체 게임 실제 화면 UI 재점검

현재 1.11.0 작업 소스의 CampaignWidgets에 기존 SF 금속 버튼 원화를 연결했다. 탐색은 무프레임+청록 선택선, 출격/확정은 금색, 자원 소비는 보라색, 초기화 확인은 적색, 보조 이동은 어두운 금속으로 구분한다. 대원 선택 타일과 선택 상태는 유지한다. 기존 button_frame_atlas_v1.png를 Resources/UI/Campaign/button-frame-atlas.png로 재사용하며 NPOT 리사이즈를 끄고 정확한 픽셀 좌표로 잘라 오른쪽 프레임이 사라지는 문제를 방지했다. 가격·저장·캐릭터·스킬 효과·콜백은 변경하지 않았다.

NIKKE 공식 App Store 실제 전투 스크린샷: https://apps.apple.com/us/app/goddess-of-victory-nikke/id1585915174 . 채택: 캐릭터/전장 중심과 주요 행동의 분리. 회피: 타 게임 캐릭터·로고·세계관 복제 및 모든 버튼에 동일 강조. 차별: 이 프로젝트의 기존 SF 아틀라스와 분대 전술 메뉴 구조 유지.

Unity2022.3.62f3 D3D11: 메뉴/도달 가능 행동 및 개인 스킬 선택·일시정지·재시도 회귀 테스트 2/2 통과. 8개 메뉴와 개인 스킬 HUD/선택창을 1280×720,1920×1080,1600×1000 실제 엔진 렌더로 확인했다. 증거: work/ui-svg-recheck/root/12-ui-final-reviewed.xml,12-final-reviewed/. 이 UI 수정 후의 최종 배포 EXE는 갱신하지 않았다. 이전 별도 작업의 229개 테스트를 이번 변경의 전체 재실행으로 계산하지 않는다.
