# SquadVsMonster 작업 규칙

## 빌드 및 실행파일 배치

지시사항 수행 완료 후 반드시 아래 순서로 실행한다.

### 빌드 방법

Unity 프로젝트. Unity Editor에서 빌드하거나 아래 CLI 명령 사용:

```bash
# Unity 설치 경로에 맞게 조정
"C:/Program Files/Unity/Hub/Editor/{버전}/Editor/Unity.exe" \
  -batchmode -quit \
  -projectPath "C:/Development/12_NIKKE" \
  -buildWindows64Player "C:/Development/12_NIKKE/release/SquadVsMonster.exe"
```

Unity CLI 빌드가 어려운 경우 사용자에게 Unity Editor에서 직접 빌드 요청.

### 실행파일 배치
- 빌드 출력: `C:/Development/12_NIKKE/Build/` 또는 `release/`
- 루트에도 동일하게 배치: `C:/Development/12_NIKKE/SquadVsMonster_v{버전}_portable.exe`

## 기획서 최신화

기능 추가/변경 후 반드시 업데이트:
- `docs/SquadVsMonster_기획서.md`
- `docs/SquadVsMonster_기획서.html`


## 게임 레퍼런스 공통 규칙 — 2026-11-06 사용자 확정

- 플레이·아트·UI 개선 레퍼런스는 항상 실제 게임으로 선정한다. 해도·박물관·회화 등 비게임 자료로 대체하지 않는다.
- 참고 게임명, 직접 확인한 화면/플레이 구간과 출처, 플레이·아트·UI별 채택/제외 요소를 기존 기획·디자인 기록에 남긴다. 가능하면 관련 게임 둘 이상을 비교하며, 미확인 자료를 실제 검토했다고 주장하지 않는다.
- 기존 게임의 핵심 경험과 아트 정체성을 보존하고 상업용 자산은 무단 복사하지 않는다. 이전 비게임 참고 기록은 보존하되 다음 해당 화면 개선에서 게임 기준으로 재검토한다. 이번 규칙 반영은 기존 아트 재검증 완료가 아니다.
- 상세 기준: `C:/Users/bada/AI-WORK-RULES.md`의 `Game references must be actual games`. 이 사용자 최신 결정은 이전 참고 방향보다 우선한다. 기존 코드·저장·동시 작업은 유지한다.
