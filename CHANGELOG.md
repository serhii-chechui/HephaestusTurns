# Changelog

All notable changes to this project will be documented in this file in accordance with the [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) guidelines.

## [Unreleased]

### Changed

- Relicensed from `GPL-3.0-or-later` to `MPL-2.0`.

## [1.0.0] - 2026-11-26

### feat
- `TurnQueue`: initiative order (fixed or re-sorted every round), rounds, skipped turns, join/leave, defeated removal, victory checks and re-entrant `EndTurn`.
- `ITurnParticipant`, `TurnQueueSettings`, `CombatEndReason`.
- `ActionPoints` per-turn budget.
