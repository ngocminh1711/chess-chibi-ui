# Chibi Realms Unity Client

Unity 6 mobile project for iOS and Android. The project is pinned to Unity 6000.3.25f1 LTS. Open this repository root as a Unity project.

## Project layout

- Assets/_Project/Scripts/Core: shared primitives
- Assets/_Project/Scripts/Domain: pure Chess and Xiangqi rules/state
- Assets/_Project/Scripts/Application: use cases and ports
- Assets/_Project/Scripts/Infrastructure: network, local persistence, content adapters
- Assets/_Project/Scripts/Presentation: board, combat animation and shared UI
- Assets/_Project/Scripts/Features: feature presenters and UI orchestration
- Assets/_Project/Scripts/App: composition root
- Assets/_Project/Tests: PlayMode casual smoke checks and rule fixtures

Open Assets/_Project as the Unity project root's main work area. Assembly Definition references encode the allowed dependencies; avoid circular references. Domain and Application assemblies do not reference UnityEngine.

## Run the demo

Open Assets/_Project/Scenes/Casual.unity. See [local play, online matchmaking and mobile builds](docs/SETUP.md).
