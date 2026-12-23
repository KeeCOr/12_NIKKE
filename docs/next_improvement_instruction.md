# Next Improvement Instruction

## Scope
SquadVsMonster formation screen only. Do not edit Unity scenes or meta files unless Unity Editor is available and EditMode tests can run.

## Goal
Add pre-battle composition reason chips for Firepower, Survival, Range, and Position so the player understands why a squad change matters before combat.

## Safe implementation path
1. Add a test in `Assets/Tests/EditMode/CombatAdvisorLogicTests.cs` for four chips generated from `CombatAdvisorLogic.GetSquadCompositionPreview`.
2. Extend `Assets/Scripts/UI/CombatAdvisorLogic.cs` with a chip string array or small chip DTO.
3. Bind the chips through `CombatAdvisorUI` only if the existing generated scene already has safe text slots. Otherwise keep this as logic-only until Unity scene editing is available.
4. Verify with Unity EditMode tests.

## Blocker this batch
Unity batchmode could not run because no valid Unity Editor license was available.


## 2026-12-01 · 로컬 전체 배포 폴더 무결성 재검사
사용자 직접 요청 범위에서 기존 source/dirty를 유지하고 전체 런타임 폴더를 새 D:/CodexBuilds/tasks/drive-release-20261201에 복제·파일별 SHA 대조했다. 표준 D:/CodexOutputs 각게임폴더에 delivery-manifest.json/READ-ME.txt/delivery-qa.json을 추가했다. EXE 단독 배포 금지와 버전/preview/필수 인접 payload를 표시했다. 외부 Drive 쓰기/업로드 없음. 정확한 게임별 실제 동작 통과/미검사 및 기존 빌드 재사용 한계는 C:/Users/bada/Documents/Codex/2026-11-04/new-chat-5/work/drive-improvements-20261201/release-repair-result.md와 각 delivery-qa.json 참조. 현재 소스 재빌드·일반 GPU/사람 입력 검수 완료를 뜻하지 않는다.


## 2026-12-01 · 명시적 private QA 실제 약점 조준 검증
정본 D:/CodexBuilds/workspaces/12_NIKKE-matchup의 기존 dirty를 유지하며 ReleaseQa/ReleaseQaBuild를 추가하고 InputManager의 입력 읽기에 Application.isBatchMode && ReleaseQa.Active && HasPointer에서만 적용되는 QA pointer override1개를 추가했다. 일반 입력·게임 규칙·아트·기존 저장은 그대로다. -qa-state-root는 명시적 batchmode/절대/사용자persistentDataPath와다른root만 허용하며 CampaignRuntime.SavePathOverride로 D에 새캠페인을격리한다. 정상StartOperation→Launch→CloseSupply/Continue→alpha선택→실제입력경로pointerpress/drag/hold/release→HEAD를향한자연발사/충돌→OnConfirmedPartHit와part.Hp감소를확인한다. HP/seed/currency/완료/event대입·강제승리·투사체직접생성없음. 첫한프레임조준은phase5 timeout RED;실제hold로변경후GREEN.최종release2frames까지포함해재빌드후새Dbuild/표준final각56/90 Win32samples모두invisible/nonforeground,exit0 PASS.증거 D:/CodexBuilds/tasks/drive-release-20261201/profiles/12-final/native-actions.json 및12-delivered/native-actions.json.정확히기존설치Unity2022.3.62f3,D TEMP/TMP.최종1.14.1preview revisionqa-aim-20261201 runtime135filesSHA비교;이전136files전체previous12보존,새build에없는옛sharedassets0.assets.resS는별도previous12-stale로보존후최종에서분리했다. GPU/사람입력/전캠페인/Drive게시검수아님.

2026-12-01 최종 추가 검증: QA pointer의 UI가림 판정은QA에서만 제공된screenposition의EventSystem.RaycastAll 결과로계산해현재OS커서위치에의존하지않게했다. 정상플레이의IsPointerOverGameObject분기는유지한다. 최초press도선택된부위의실제콜라이더중심에서시작하고hold중실시간부위위치를따른뒤release2frames를처리한다. root검증거절시privateD TEMP fallback을먼저설치해잘못된QA인수가정상저장으로떨어지지않게했다. 최종Dclean57/표준final58Win32samples,exit0/confirmedHEADphysicsHit+HPdecrease,모든HWND invisible/nonforeground. 상대rootactualexit2. 최종근거 profiles/12-pointer-final/native-actions.json,profiles/12-published-local-final/native-actions.json 및 boundary/12.json (공통base D:/CodexBuilds/tasks/drive-release-20261201). 최종전중간입력실패/중단로그는보존했으며이최종검사가앞선중간QA결과를대체한다.


## 2026-12-02 · 결과 관측과 조언 정합성 개선 (진행 중)
mode=implementation; owner=/root/improve12. 사용자 페르소나 제안 후 병렬 개선 승인 범위. 정본 D:/CodexBuilds/workspaces/12_NIKKE-matchup, HEAD e3ec959dd8060f2791774204cd5f3fd325a77004. 기존 dirty/Dec1 private QA 보존. current_scope=CombatAdvisorLogic/ResultUI/결과 회귀 테스트/ReleaseQa의 명시적 fixture 확장/버전/paired GDD·기획·업데이트; 나머지는 other_work. source-before 체크포인트 D:/CodexBuilds/tasks/12-persona-20261202/source-checkpoint.json.
기대: 결과는 종료 시 보스/방벽 HP·전투불능·재장전 수만 사실로 표시한다. 약점 명중·누적 공백·선후 원인은 계측 부재로 단정하지 않는다. 역할/코어 조언은 다음 시도 조건부 실험으로 구분한다. 인간 판단=핵심 경험·밸런스·아트 유지/인과관계 및 재미 개선 검증은 별도. 원인=GetWaveResultSummary가 5개 최종값에서 전투 이력을 추측하며 GameManager와 HUD가 이를 결과 UI로 전달. 기존 이벤트는 누적 결과 집계가 아니므로 이번은 정직한 fallback 수정으로 제한. 외부 게시/Drive/commit/push/새 엔진 설치 없음. 완료 근거=RED→GREEN, 전체 Edit 및 필요한 Play/최종 private QA, 전체 runtime manifest/SHA·원자 교체. Unity는 root slot 허가 전 실행하지 않음.

2026-12-02 추가 검증/hold: root가 manager 기록 없음에도 패배 제목/색을 쓰던 문제를 독립 지적. 해당 회귀 RED25중24/1 확인 후 중립 제목·Muted/중립패널로 최소 수정. 전체 Edit203중201PASS/2FAIL(exit2). 실패=CampaignIntegrationTests.NewRosterMembersHaveCenteredPivotsToShareSquadGrounding, MapViewTests.CombatMapUsesDiagonalBackgroundAndGroundedProps. 원인=pre-full QA306파일 SHA snapshot 이후 소스 PNG/meta11개 사라짐; 삭제 주체/의도 미확정. root 지시로 canonical 복원·기대약화 없이 hold/Unity0. 상세 파일과 이전 SHA D:/CodexBuilds/tasks/12-persona-20261202/missing-assets-hold.json. 기존 final1.14.1 전체 보존. 다음=리소스 변경 주체/의도와 검증된 입력을 root가 확인한 뒤 full regression/build 재개.

12 hold 인수기록: 누락13경로를 git HEAD/기존4refs에서 읽기전용 확인했으며 history object0/동일SHA후보0. git restore/reset/원본복원/새자산생성 없음. 기존최종1.14.1 runtime135개 SHA errors0 및 정상저장2개SHA불변 확인, Unity0. 소스1.14.2 구현과 fullEdit201/203 검증은 유지하되 제품/실행lane 완료 아님. 남은 fullPlay/metrics/build/native/publish는 root의 리소스 소유·의도/입력결정 뒤 재개. learning_result=evidence_updated; rule_target=AI-WORK-RULES existing concurrent work preservation; foundation_result=reused (기존 hidden QA/전체payload 계약; 실행 미완료).

2026-12-02 사용자 중복 정리 정정으로 hold 재개: root 조정 아래 같은SHA 캐릭터8개를 generated_images→canonical Assets로 Move-Item8/8(캐시원본경로없음), 배경은기존bg_command한개로Scene/Roster/Editor참조연결. meta3재구성은기존GUID/subID/임포트규칙으로누락전SHA완전일치. 추가소유=Game.unity/Roster.asset/MapViewPass/CampaignSetup/MapViewTests/RetainedAssetIdentityTests/metadata3/inventory. 증거 task dedupe-source-checkpoint/eight-character-move-receipt/meta-reconstruction-receipt.json. Unity는46압축후root재허가대기, 실제임포트/전체회귀/빌드/최종런타임은미완료.

2026-12-02 최종(verified_local_scope): source/final1.14.2 preview. Edit206+GPUPlay56+freshMetrics1=263PASS; full source identity3case와PNG8/meta3SHA불변. 초기missing2FAIL→최신사용자dedupe정정으로단일원본연결후fresh해결; NullGfx fullPlay SIGSEGV→숨김D3D11 1회56PASS. buildexit0,stage/final132runtimeSHA/manifest일치·이전135전체previous-full보존/rename. stage naturalHEAD1+명시적injected결과4 PASS,final naturalHEAD 재기동94샘플PASS,무visible/foreground. Native3해상도요청의실관측은전부1424x714이므로3actual검수아님. 사람학습/재미/전체자연전투/미감은미검증. 같은전체suite불필요재실행없이최종경로실행·SHA검증으로마감. learning_result=applied; rule_target=기존동시작업보존/엔진정합참조·관측근거규칙; foundation_result=reused(기존hiddenQA+전체runtime계약,공유game-release.cjs무수정).

2026-12-02 viewport보충: finalbyte불변 GPUclean-win1회(D3D11)에서요청=실제1280×720/1920×1080/1600×1000모두결과글자맞춤/보상비겹침PASS. exit0/38Win32sample무표시·무전면/화면파일0. 최초NullGfx viewport한계는clean-win범위해결,loss3fixture는기존1424×714관측. 제품재빌드없음,추가반복없음.


## 2026-12-05 부위별 피드백

2026-12-05 v1.14.3 preview 소스 구현: 일반 명중은 기존 작은 스파크를 쓰고, 실제 첫 부위 파괴는 짧은 주황/흰색 26개, 실제 코어 잠금→노출 전이는 청록/파랑 22개 입자로 구분한다. 이미 활성인 첫 상태만으로 전이를 추정하지 않고 반복 HP 알림은 노출 효과를 재실행하지 않는다. 기존 코어 집중 사격 안내를 재사용한다. 파괴 후 누적 피해 브레이크는 별도 기존 규칙을 유지하며 파편을73→30개, 최대 수명 약1.04→0.61초로 줄였다. 부위 셀은 잠금/파괴와 실시간 HP%를 구분하며 기존 실제 셀 글꼴의 한글4자 및 폭 검사를 통과했다. 기존 명중/포탄/총구/사망, 피해 수치·보스 이동·카메라·저장 규칙은 유지한다. 실제 조준 부위와 피격 부위의 불일치는 아래 판정 수정으로 바로잡았다. PlayMode59개 및 별도 계측1개, EditMode222개 통과. 표준1.14.3 최종본은 아래 최종 로컬 반영 검증까지 마쳤다. 사람의 체감·청감·전체 캠페인 검증을 뜻하지 않는다.

### 조준 탄환의 부위 판정 수정 (2026-12-05)
- 조준할 부위를 고른 탄환은 같은 보스의 다른 부위 충돌체(파괴된 부위 포함)를 통과하고, 고른 부위의 충돌체에 실제로 닿았을 때만 피해를 준다. 이렇게 해서 CHEST를 조준하면 실제로 CHEST에 피해가 들어가고, CHEST를 파괴하면 CORE가 열린다.
- 피해를 다른 부위로 옮기거나 강제로 맞히지 않는다. 탄퍼짐 때문에 고른 부위를 벗어난 탄은 보스 부위에 피해를 주지 않고 사거리나 수명이 끝나면 사라진다.
- 조준 부위가 없거나, 알 수 없거나, 아직 비활성(CHEST 파괴 전의 CORE)인 경우에는 처음 닿은 부위에 맞는 기존 판정을 유지한다.
- 미니언 차단, 지형, 사거리, 피해 수치, 특수 보너스, 로켓 스플래시, 파괴 부위의 70% 피해 규칙은 바뀌지 않는다.


## 2026-12-05 최종 로컬 검증

2026-12-05 v1.14.3 preview 최종 로컬 반영 확인: PlayMode63개+별도 계측1개, EditMode222개 통과. 후보와 표준 실행본에서 실제 스쿼드 선택·포인터 누르기/유지/놓기로 전원 CHEST 배정, 실제 탄환 흉부 명중·파괴, 실제 CORE 활성화, 서로 다른 색의 파괴/코어 입자 쌍이 방출되는 경로를 확인했다. 조준 부위 판정은 실제 이동 탄환으로 앞 부위 통과 시 무피해와 선택 부위 도착 후 피해를 검증했고, 무지정·미등록·비활성 타깃 대조군도 통과했다. 에너지100 기존 검사는 우연한 자동 명중에 의존하지 않도록 명시적 명중 입력 수를 보완했으며 실제 충전 규칙은 유지했다. 현재 소스와 빌드 입력 및 표준 전체 런타임 파일을 대조했다. 표준 실행 위치 D:/CodexOutputs/SquadVsMonster/SquadVsMonster.exe; 인접 Data·MonoBleedingEdge·UnityPlayer.dll을 함께 보존해야 한다. 검증은 비가시·무음 자동 실행과 입자 상태 관측 범위이며 사람의 시각적 선호·학습·재미·청감이나 전체 캠페인 밸런스 검증을 뜻하지 않는다.


## 2026-12-23 PlayMode release investigation (in progress)

Source HEAD bdd983e; existing untracked InitTestScene files are other/generated work and remain untouched. Scope: CombatSpriteMotionPlayTests.cs fixture only, no gameplay logic or assets. The previous failure had distance 0.273 from a resolved terrain contact while attackRange was 0.4 before perspective scaling; movement must be checked away from blocking terrain, while the original movement and visual assertions remain. Added a clear-ground placement in the test; verification and release pending. Owner: Codex, small bounded test-fixture correction and independent test. Next: rerun isolated, full PlayMode and EditMode, then build only if all pass; verify full Unity payload before Git/Drive.

2026-12-23 follow-up: clear-ground movement fixture passed 4 isolated PlayMode runs. The full PlayMode run produced 64/65; MetricsFlowTests counted records emitted by earlier tests in the same telemetry file. MetricsFlowTests now records its baseline before its own Launch and counts only subsequent records; all event assertions remain. Full suite retry in progress with a fresh metrics root. This changes test fixtures only; gameplay and persistent user data are untouched.

2026-12-23 verification: PlayMode 65/65 and EditMode 222/222 passed. Fresh Windows build based on bdd983e and the two test-fixture corrections passed private, muted native QA using actual commands, chest hits/destruction, core activation and particle checks. Payload 132 files / 327841009 bytes; final D:/CodexOutputs/SquadVsMonster; prior final preserved at D:/CodexOutputs/SquadVsMonster-backup-20261223-before-promote. Unity EXE launcher hash f5f73d8616a2500e0fb0223d83774e2d7f6a74c1bbdad772f4fefc9bf5812036 alone does not identify the payload. Source-to-remote diff includes a deleted historical Assets/icon.png; keep existing remote branch untouched until intent is verified. Drive synchronization and cloud metadata verification pending. Unity package ecosystem audit command unavailable; no dependencies changed.

2026-12-23 closeout: latest tested build promoted to standard local release and copied to Drive sync folder F:/내 드라이브/21_프로젝트_현황/03_PC_최신빌드/12_SquadVsMonster. Remote Drive folder 1_71NOHIC1fAQYK2JEdim5H0O53T3Tyuj verified 137/137 delivered files via individual SHA-256 metadata, including all 132 Unity runtime files. Three older level*.resS files exist only in Drive and were preserved. Verified source and fixture changes pushed to new remote branch codex/squad-release-20261223 at be7294bec31df0f861ebb8b414935763d34fd6e6; existing branch left intact because historical Assets/icon.png deletion remains unclassified. Local four untracked Unity scene/meta files preserved. Human play/audio acceptance not claimed; Unity package security audit unavailable.
