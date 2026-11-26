# Hephaestus Turns

Hephaestus Turns is a part of the Hephaestus framework. It runs turn-based combat: an initiative-ordered turn
queue with rounds, skipped turns, joining and leaving participants and automatic victory checks, plus an
action-point budget. It has no dependencies and no scene components — plug it into any game loop.

## Features

- `ITurnParticipant` — initiative, team, "can act" and "defeated" flags.
- `TurnQueue`:
  - orders participants by initiative (ties keep the join order, or use a custom tie-breaker);
  - order fixed at combat start or re-sorted every round (`TurnOrderMode`);
  - events: `CombatStarted`, `RoundStarted`, `TurnStarted`, `TurnSkipped`, `TurnEnded`, `OrderChanged`, `CombatEnded`;
  - participants that cannot act are skipped (with `TurnSkipped`, so stun counters can tick);
  - defeated participants are removed; combat ends when one team is left or nobody can act;
  - `EndTurn()` may be called from inside a `TurnStarted` handler (AI turns) — the queue advances iteratively.
- `ActionPoints` — spend / refill / change the maximum, with a `Changed` event.

## Installation

```json
{
  "scopedRegistries": [
    {
      "name": "WTFGames",
      "url": "https://upm.wtfgames.com.ua/",
      "scopes": ["com.wtfgames.hephaestus"]
    }
  ],
  "dependencies": {
    "com.wtfgames.hephaestus.turns": "1.0.0"
  }
}
```

## Usage

```csharp
var queue = new TurnQueue(new TurnQueueSettings { orderMode = TurnOrderMode.FixedAtStart });
queue.TurnStarted += OnTurnStarted;
queue.CombatEnded += OnCombatEnded;

queue.Begin(new ITurnParticipant[] { player, rat, dog });

private void OnTurnStarted(TurnQueue queue, ITurnParticipant participant)
{
    if (participant is EnemyCombatant enemy)
    {
        enemy.TakeTurn(queue); // calls queue.EndTurn(enemy) when done
    }
}

// After an attack that may have killed someone:
queue.RemoveDefeated();
```

## Requirements

- Unity 2022.3 or newer.

## License

Copyright (C) 2026-2026 Serhii Chechui (WTFGames).

Hephaestus Turns is free software: you can redistribute it and/or modify it under the terms of the GNU General
Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option)
any later version (`GPL-3.0-or-later`). See [LICENSE.md](LICENSE.md) for the full text.
