# Agent instructions

These instructions apply to every agent session working in this repository.

## Mandatory project skill

Before investigating or editing application code on every invocation, read and follow:

.agents/skills/chibi-unity-conventions/SKILL.md

Do this even when a previous turn or agent already read it. Treat the skill as the coding checklist for this repository.

## Repository rules

- This is a Unity 6 mobile client targeting iOS and Android. Follow shared architecture/FEAT/API contracts in ../Chess/docs/.
- Keep Domain and Application free of UnityEngine/GameObject dependencies; preserve asmdef inward references and no cycles.
- Server state is authoritative for online matches, ranked results and collection rewards. Animation never changes game state.
- Use ADR-001 coordinate/rulesVersion conventions. Do not alter the canonical coordinate system for board rotation.
- Do not commit Library, Temp, Obj, Builds, local settings, signing credentials, secrets or player data.
- Do not create tests or run tests unless the task or user explicitly requests them. If requested, map cases to TC-FEAT-###-US#-## and use EditMode/PlayMode appropriately.
- Keep platform tokens in the secure-storage adapter; do not use PlayerPrefs or logs for secrets.
