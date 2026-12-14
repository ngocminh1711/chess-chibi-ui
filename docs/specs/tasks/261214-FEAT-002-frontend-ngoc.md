---
feature: FEAT-002
name: Board and rules — Unity client design
owner: Ngoc
scope: frontend
flow: greenfield
plan: 261214-FEAT-002-004-vertical-slice-plan.md
feature_solution: ../../../../Chess/docs/features/FEAT-002-board-rules-solution.md
original_task_file: ""
status: Draft
created: 2026-12-14
updated: 2026-12-14
estimated_effort: 10-14 hours
origin_commit: uninitialized
---

# FEAT-002: Bàn cờ và luật — Mobile Design Tasks (Ngoc)

**Plan**: [261214-FEAT-002-004-vertical-slice-plan.md](../../../../Chess/docs/plans/261214-FEAT-002-004-vertical-slice-plan.md) | **Owner**: Ngoc | **Status**: Draft

> Repo mục tiêu: `chess-ui/` (Unity 6). Solution, shared contracts và ADR-001/002 đã có tại `Chess/docs`; hoàn thiện Unity design, xác nhận project paths khi scaffold, rồi sinh implementation tasks.

## 0. Input Requirements

| # | Artifact | Path | Read Mode | What to Extract |
|---|---|---|---|---|
| 1 | Task này | this file | FULL | Phạm vi thiết kế và dependencies |
| 2 | SRS | `../../../../Chess/docs/srs/srs-v0.10.md` | FR/NFR + §8–10 | Unity 6, offline, two rulesets, mobile/performance targets |
| 3 | FEAT-002 | `../../../../Chess/docs/features/FEAT-002-board-rules.md` | FULL | Board, input, legal moves, rules and AC/TC |
| 4 | FEAT-003 | `../../../../Chess/docs/features/FEAT-003-guest-account.md` | Identity stories | Guest/link/restore client behavior |
| 5 | FEAT-004 | `../../../../Chess/docs/features/FEAT-004-online-match.md` | FULL | Queue/match/move/reconnect contract requirements |
| 6 | Art concept | `../../../../Chess/docs/design/in-match-visual-concept-v0.1.md` | FULL | Board orientation, piece readability, effect modes |
| 7 | Existing code | `chess-ui/` | FULL | Unity project scaffold and AGENTS.md conventions exist; feature implementation has not started |
| 8 | Architecture/API design | `../../../../Chess/docs/{architecture,api}/` | FULL relevant contracts | Read current shared contracts before code tasks |
| 9 | ADR-001 | `../../../../Chess/docs/architecture/decisions/ADR-001-rules-engines-and-move-contract.md` | FULL | Client rules adapter, canonical coordinates and state version |
| 10 | ADR-002 | `../../../../Chess/docs/architecture/decisions/ADR-002-demo-data-retention.md` | FULL | Demo data reset and offline account/history expectations |

### Per-Task Pre-Implementation Checklist

- [ ] Confirm feature solution and target Unity project paths before code tasks.
- [ ] Keep board rules deterministic and independent from animation presentation.
- [ ] Implement against accepted ADR-001: C# Chess rules adapter and project-owned Xiangqi rules; do not add another rules package without revising the ADR.

## Task Format

Design task groups own artifacts and acceptance checks. They do not write application code, so no code Contract Block is applicable yet. Every later code task must include a verified Contract Block.

## Phase 1: Unity project and client boundaries

<!-- tracing
origin_commit: uninitialized
expected_scope: Define Unity project settings, scene/module boundaries and client-side game state ownership.
state: [ ] pending
completed_at:
completion_commit:
-->

- [ ] T001 [P] Define Unity 6 project baseline for iOS/Android, 2.5D board/chibi render, input, asset bundles and quality tiers.
  **Work Group**: WG-01 (design checks 1-4)
  **Trace**: FR-002, FR-012, FR-014; NFR-003, NFR-004, NFR-007
  **Acceptance**: Record render pipeline/version, orientation, scene bootstrap, asset loading split, target settings and build/profile gates; avoid picking package versions without compatibility review.
- [ ] T002 [P] Define client domain model and boundaries for Chess/Xiangqi board state, legal-move generation, offline persistence and server snapshots.
  **Work Group**: WG-02 (design checks 1-5)
  **Trace**: FR-002, FR-003, FR-004, FR-015, FR-016; NFR-001, NFR-005, NFR-008
  **Acceptance**: Rules/state are pure domain code separate from Unity objects/animation; define typed numeric `file/rank`, canonical perspective, state serialization and `rulesVersion` exactly as ADR-001.

## Phase 2: Rules, input and visual integration

<!-- tracing
origin_commit: uninitialized
expected_scope: Design board interaction and two local rules implementations before coding.
state: [ ] pending
completed_at:
completion_commit:
-->

- [ ] T003 Define mobile board presentation/input for 8×8 Chess and 9×10 Xiangqi intersections, including legal-move selection and promotion flow.
  **Depends on**: T001, T002
  **Work Group**: WG-03 (FEAT-002 AC-US1/US3 scenarios)
  **Trace**: FR-001, FR-002, FR-003, FR-015, FR-016; NFR-003
  **Acceptance**: Board geometry/orientation, touch areas, selection cancellation, legal-target/result feedback and safe areas are defined; view rotation never changes canonical wire coordinates.
- [ ] T004 Record the ADR-001 client rules strategy and define deterministic conformance fixtures with backend.
  **Depends on**: T002; coordinate with `chess-api` T002–T004
  **Work Group**: WG-04 (engine decision checks 1-4)
  **Trace**: FR-003, FR-004, FR-015, FR-016; NFR-001, NFR-005, NFR-008
  **Acceptance**: Solution specifies C# Chess adapter and custom Xiangqi rules without JS runtime/IL2CPP bridge; defines shared FIDE/WXF fixtures and EditMode coverage. Unmatched client state is replaced by server snapshot online and logged with rulesVersion; WXF edge-case gaps block ranked/public release.
- [ ] T005 Define offline save/recovery and resource fallback for incomplete downloads or unavailable cosmetic assets.
  **Depends on**: T001, T002
  **Work Group**: WG-05 (offline edge scenarios)
  **Trace**: FR-004, FR-012; NFR-005, NFR-007
  **Acceptance**: Local game state recovery, rules data availability and default-art fallback are specified; missing remote cosmetics never block gameplay.

## US1: Chọn và đi nước trên board (Priority: P1)

<!-- tracing
origin_commit: uninitialized
expected_scope: Convert board/rules requirements into code-ready mobile solution components.
state: [ ] pending
completed_at:
completion_commit:
-->

- [ ] T006 Write Unity feature solution for FEAT-002 (client scope), including component wiring, touch flows, local state lifecycle, performance test strategy and authoring structure.
  **Depends on**: T001–T005
  **Work Group**: WG-06 (solution sections 1-9)
  **Trace**: FR-002, FR-003, FR-004, FR-012, FR-015, FR-016
  **Acceptance**: Solution defines concrete scene/component/file paths and maps every FEAT-002 AC/TC to implementation scenarios; all missing rules and package decisions are explicit.
- [ ] T007 Convert FEAT-002 client AC/TC to implementation tasks with scenario groups and Contract Blocks.
  **Depends on**: T006
  **Work Group**: WG-07 (solution §7 scenarios)
  **Trace**: FR-002, FR-003, FR-004, FR-015, FR-016; NFR-003, NFR-005, NFR-007
  **Acceptance**: Every code task references verified Unity paths/interfaces, max 5 scenarios, and has entry/exit criteria.

## US2: Client tích hợp account và online match (Priority: P1)

<!-- tracing
origin_commit: uninitialized
expected_scope: Plan mobile-side identity/transport integration with server contracts.
state: [ ] pending
completed_at:
completion_commit:
-->

- [ ] T008 Define client auth/session adapter and account-conflict UX against API contract from `chess-api`.
  **Depends on**: API contract task T004 and backend FEAT-003 solution
  **Work Group**: WG-08 (FEAT-003 AC-US1/US2/US3 scenarios)
  **Trace**: FR-011, FR-014; NFR-006
  **Acceptance**: Secure token storage, refresh/logout/link states, conflict messaging and session restore are specified without logging secrets.
- [ ] T009 Define Socket.IO Unity transport, queue/match client state machine and reconnect UI from backend event schema.
  **Depends on**: API task T004
  **Work Group**: WG-09 (FEAT-004 AC-US1/US2/US3/US4 scenarios)
  **Trace**: FR-005, FR-006, FR-009; NFR-002, NFR-008
  **Acceptance**: Transport package decision, event ack/reject behavior, sequence dedup, snapshot replacement, cold-start UX and clock display are specified.
- [ ] T010 Write Unity client feature solutions for FEAT-003/004 and generate implementation task groups.
  **Depends on**: T008, T009 and API feature solutions
  **Work Group**: WG-10 (solution sections 1-9)
  **Trace**: FR-005, FR-006, FR-009, FR-011, FR-014
  **Acceptance**: Solutions carry ADR-001 coordinate/state contract, concrete target Unity paths, diagnostics IDs and FEAT/AC/test mapping; task dependencies match backend fixture/contract delivery.

## Polish

<!-- tracing
origin_commit: uninitialized
expected_scope: Align client architecture and implementation plan with central SRS and backend contracts.
state: [ ] pending
completed_at:
completion_commit:
-->

- [ ] T011 Cross-check Unity plans against 30 FPS/≤800 MB/≤350 MB targets and identify the vertical-slice measurement scene.
- [ ] T012 Verify all internal links and FEAT/SRS version pins before marking tasks Ready.

## Summary

| Phase | Tasks | Effort | State |
|---|---:|---:|---|
| Phase 1: project/client boundaries | 2 | 2–3h | ⬜ |
| Phase 2: board/rules design | 3 | 3–4h | ⬜ |
| US1: board solution/task generation | 2 | 2–3h | ⬜ |
| US2: account/realtime solution | 3 | 2–3h | ⬜ |
| Polish | 2 | 1h | ⬜ |
| **Total** | **12** | **10–14h** | |

