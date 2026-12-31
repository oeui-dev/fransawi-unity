# Agents

This repository is built by a team of agents, each owning one area of the game.

**Start here: [`Agents/00_Orchestrator/TASK_BOARD.md`](Agents/00_Orchestrator/TASK_BOARD.md).**

- `Agents/ASSET_REGISTRY.md` — every asset, its licence and its path, so nothing is duplicated.
- `Agents/MEASUREMENT_RULES.md` holds how to write a band, a prediction or a score against a frame, and the three times the lighting role got it wrong.
- `Agents/01_…` through `Agents/20_…` — one folder per role, each with its own `REPORT.md`.
- `design/` — the game's design documents and the world bible.

Every branch builds itself; frames from the running build land on `shots-<branch>`. Only
`street3d` publishes the installable APK and the playable preview.
