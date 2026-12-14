---
feature: FEAT-002/003/004
name: Mobile rules, board, guest identity and realtime vertical slice
owner: Ngoc
scope: frontend
flow: greenfield
plan: ../../../../Chess/docs/plans/261214-FEAT-002-004-vertical-slice-plan.md
feature_solution: ../../../../Chess/docs/features/FEAT-002-board-rules-solution.md, ../../../../Chess/docs/features/FEAT-003-guest-account-solution.md, ../../../../Chess/docs/features/FEAT-004-online-match-solution.md
status: In Progress
created: 2026-12-14
updated: 2026-12-14
estimated_effort: 28-42 hours
origin_commit: 05af91cf88b991bce8304b02bd9b51c6869515ca
---

# FEAT-002–004: Mobile implementation tasks

**Plan**: shared vertical-slice plan in `Chess/docs/plans/261214-FEAT-002-004-vertical-slice-plan.md`  
**Status**: In Progress

## Implementer pre-read

- This task and each Contract Block below.
- Shared FEAT-002/003/004 specs and solutions, API-001, ADR-001/002 and system architecture in `Chess/docs/`.
- `AGENTS.md` and `.agents/skills/chibi-unity-conventions/SKILL.md`.
- `docs/NETWORKING.md` before selecting or updating the Socket.IO client.

## Task groups

- [x] T001 [US1] Implement pure C# chess and Xiangqi domain rules.
  **Trace**: FEAT-002 AC-US1-01..04, AC-US2-01..04; TC-FEAT-002-US1-01..03, TC-FEAT-002-US2-01..03.
  **Acceptance**: Deterministic domain rules use numeric ADR-001 coordinates, enforce legal moves/self-check, chess special moves and Xiangqi blockers/river/palace/flying generals; produce versioned immutable next state and terminal outcomes. No Unity API references.
  **Contract**:
    - **Files**: `Assets/_Project/Scripts/Domain/Chess/`, `Domain/Xiangqi/`, shared state/value types under `Domain/Shared/`.
    - **Assemblies**: `ChibiRealms.Domain` references only `ChibiRealms.Core`; `noEngineReferences=true`.
    - **Version**: `chess-fide-demo-v1`, `xiangqi-wxf2018-demo-v1`; never accept notation as a move command.
    - **Validation**: EditMode tests use TC IDs; full WXF repetition/chase stays a release gate until conformance cases pass.

- [x] T002 [US1] Build an interactive offline board vertical slice for both games.
  **Depends on**: T001.
  **Trace**: FEAT-002 AC-US1-01..04, AC-US2-01..04, AC-US3-01..03; TC-FEAT-002-US3-01..03.
  **Acceptance**: User can select Chess or Xiangqi, make legal touch moves, see turn/check/result status and restart; illegal moves preserve state. Board/piece art has deterministic fallback; orientation never changes canonical coordinates.
  **Contract**:
    - **Files**: `Presentation/Board/`, `Presentation/UI/`, `Features/Match/`, scene bootstrap in `Assets/_Project/Scenes/`.
    - **Assembly direction**: Presentation depends on Application/Domain; Feature composition does not put game logic into MonoBehaviours.
    - **Assets**: every scene/prefab/script change includes matching `.meta` file.
    - **Persistence**: local recovery stores schema/rules version; do not store auth tokens in PlayerPrefs.

- [x] T003 [US1] Add guest bootstrap and secure session persistence.
  **Depends on**: backend T003.
  **Trace**: FEAT-003 AC-US1-01..03; TC-FEAT-003-US1-01..03.
  **Acceptance**: On first online launch, create/restore a guest session; on backend unavailability, offline board remains usable and guest retry is visible. Credentials use platform secure storage; no secrets in logs.
  **Contract**:
    - **Files**: `Features/Identity/`, `Infrastructure/Persistence/`, `Infrastructure/Networking/`.
    - **HTTP**: `POST /v1/identity/guest`, `GET /v1/profile`, Bearer access token; DTOs mapped at Networking boundary.
    - **Secure storage**: Android Keystore and iOS Keychain adapter; if no verified adapter is present, do not persist refresh credentials.

- [x] T004 [US2] Implement Socket.IO casual queue/match/move/reconnect client.
  **Depends on**: backend T004–T005 and a passing client-library/platform spike.
  **Trace**: FEAT-004 AC-US1-01..04, AC-US2-01..04, AC-US3-01..04; TC-FEAT-004-US1-01..03, TC-FEAT-004-US2-01..03, TC-FEAT-004-US3-01..03.
  **Acceptance**: Authenticated guest can queue casual, receive the server-created match/snapshot, submit moves with eventId/expectedSequence and reconcile commits; reconnect requests a full snapshot. Ranked is disabled pending FEAT-005 eligibility.
  **Contract**:
    - **Files**: `Infrastructure/Networking/`, `Features/Match/`, `Application/` match use cases.
    - **Socket**: `/game`, `auth.accessToken`, protocolVersion and API-001 event names/ack shapes. Transport data never enters Domain.
    - **Required client spike**: verify pinned package under Unity 6000.3.25f1 on Android/iOS IL2CPP; prove auth, Socket.IO v4 namespace/ack, reconnect, polling fallback, serialization/AOT and Unity main-thread dispatch.
    - **Failure behavior**: bounded retries with visible reconnect state; accepted server snapshots replace local online state.

- [-] T005 [US2] Package Android/iOS vertical-slice builds and execute device smoke checks.
  **Depends on**: T001–T004.
  **Trace**: FEAT-002/003/004 user flows; mobile NFRs.
  **Acceptance**: Build both targets using locally available signing/dev settings; verify fresh guest, offline Chess/Xiangqi, casual queue, two-client move sync, disconnect/reconnect and safe-area/input behavior. Record device/OS/build/trace IDs; no signing credentials in repo.
  **Contract**:
    - **Targets**: Android ARM64 and iOS device; simulator/editor runs do not replace device smoke checks.
    - **Artifacts**: local ignored build outputs only; commit source/settings and non-secret reproducible instructions, not APK/IPA or provisioning files.
    - **Blockers**: absent physical devices or Apple signing environment are recorded explicitly rather than reported as passed.

## Verification and completion

- Add requested EditMode/PlayMode cases mapped to TC IDs; run Unity batchmode import/build before platform builds.
- Update Networking spike findings and selected package/version in `docs/NETWORKING.md` only after evidence supports the choice.
- Keep provider link/restore, ranked match/settlement, AI, full WXF repetition adjudication and polished chibi cinematics outside this first vertical slice unless explicitly completed and verified.

## Kết quả chạy 2026-12-14

Unity 6000.3.25f1 đã import project, chạy PlayMode và build cả hai nền tảng. EditMode `DomainRules` đạt 6/6 với `TC-FEAT-002-US1-01..03` và `TC-FEAT-002-US2-01..03`, mirror đúng sáu test backend; số nước hợp lệ khai cuộc cờ tướng trên client là 44, khớp server (gồm nước pháo nhảy qua pháo ăn mã `(1,2)→(1,9)`). PlayMode `TC_FEAT_004_US2_TwoGuestsCommitAndFinish` đạt 1/1 khi hai client C# ghép trận, gửi nước, nhận snapshot và kết thúc qua Socket.IO server thật.

APK debug IL2CPP ARM64 tại `Builds/Android/ChibiRealms.apk` (thư mục bị gitignore); Xcode project iOS IL2CPP tại `Builds/iOS/Unity-iPhone.xcodeproj`, xuất từ batchmode. `docs/NETWORKING.md` ghi pin SocketIOUnity 1.1.5 commit `00e176c` và luồng reconnect/refresh.

Blocker còn mở của T005: không có thiết bị Android nào gắn qua adb (đã kiểm tra lại, danh sách thiết bị trống) và chưa có môi trường ký Apple, nên kiểm thử trên máy thật chưa chạy — không tính là đã qua. WXF lặp/đuổi và ranked vẫn là gate thuộc FEAT-005.
