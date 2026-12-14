---
name: chibi-unity-conventions
description: Apply Chibi Realms Unity 6, C# assembly boundaries, offline/online state, mobile performance, diagnostics and feature traceability conventions to every client coding task.
---

# Chibi Unity conventions

This skill is mandatory for code changes in chess-ui. AGENTS.md requires rereading it at the start of every agent invocation that touches code.

## Before editing

1. Read the linked task and Contract Block; identify FEAT, AC, TC, dependencies, Unity assemblies and target files.
2. Read relevant feature solution, ADR, API contract and architecture sections.
3. Inspect existing scene/prefab/scripts and their .meta files before editing.
4. Keep feature and asset changes inside the owning feature path and update shared traceability/docs when a contract changes.

## Assembly and layer rules

- C# namespaces and assembly names use ChibiRealms.*; types use PascalCase. Use the established member/field conventions in adjacent files.
- Preserve asmdef dependency direction: App composition root may reference all layers; Presentation/Features may depend on Application and Domain; Application may depend on Domain/Core; Domain depends only on Core.
- Domain and Application assemblies have no UnityEngine references. Do not put MonoBehaviours, ScriptableObjects or scene references in them.
- Infrastructure implements ports for networking, secure storage, content and local persistence. UI does not access sockets, PlayerPrefs or Prisma/server concepts directly.
- Prefer small feature-specific components over global managers, service locators, static mutable state or circular assembly references.
- Add both the asset and its Unity .meta file. Avoid moving assets without moving/validating their meta GUID.

## Gameplay authority and state

- Offline rules/AI own only local matches. Online server snapshots and committed sequence are authoritative.
- Use ADR-001 numeric file/rank and promotion contract. Board rotation is presentation-only.
- Socket payload DTOs are mapped at the Networking boundary; do not leak transport types into Domain. Use the pinned transport and read docs/NETWORKING.md before changing it.
- Animation, chibi combat, cosmetic assets and audio consume committed capture events and never decide capture, result, rank or gacha reward.
- Addressables and ScriptableObjects hold optional presentation content/config only; never secrets or authoritative economy/ranked values.
- Store provider/session tokens only through the secure storage adapter, never PlayerPrefs or logs.

## Mobile and asset practices

- Profile on target Android/iOS devices against the NFR budget; avoid per-frame allocations, blocking main-thread network work and unbounded asset retention.
- Keep touch controls and safe-area behavior platform-aware. Use the Unity Input System already declared in Packages/manifest.json.
- Include a safe fallback when remote cosmetic content is missing/offline. Do not make board rules or match entry depend on a cinematic asset.
- Use scene composition roots for dependency wiring; keep scene components thin.

## Diagnostics and traceability

- Map code and scene/prefab changes to FEAT/AC, solution component, task and TC ID.
- On online mismatch/error, include traceId, matchId, eventId/sequence, app version, platform and stable error code when available.
- Never log access/provider tokens, personal data or chat text.
- Update the traceability matrix when ownership or target paths change.

## Validation

- Create/run tests only when requested by the task or user; keep requested tests aligned to EditMode/PlayMode and stable TC IDs.
- Run Unity batchmode/import/build validation only when Unity Editor is installed and the task requests verification.
- Do not claim the project compiles when Unity Editor has not imported it.
