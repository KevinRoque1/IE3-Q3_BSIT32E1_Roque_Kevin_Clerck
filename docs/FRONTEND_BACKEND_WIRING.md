# Visual Frontend + Backend Wiring

**Current app:** vanilla `index.html` + `app.js` + `styles.css`; no framework; `demo` no API; `live` not fully wired.  
**Contract:** `docs/INSTRUCTIONS.md`; `AGENTS.md` only at `D:\loa\itelec\AGENTS.md`. **No app code edited.**

## `demo` vs `live`

```mermaid
flowchart LR
  UI["Frontend turns + display unchanged"] --> M{"mode"}
  M -->|demo| D["No API; local rendering"]
  M -->|live| L["POST start → store ids → POST turn once per F# → GET scoreboard → POST finish"]
```

**Only `live` adds transport. `demo` remains no API.**

## End-to-end `live` flow

```mermaid
flowchart TD
  A["Player setup 2–6; start"] --> B["POST /api/game/start"]
  B --> C["Store gameId/sessionId + stable playerId + turnOrder"]
  C --> D["Frontend schedules turns; unchanged<br/>P1 F1 → P2 F1 → P1 F2; F1..F10"]
  D --> E["Choose STRIKE=10 or pins 0–9 + Submit"]
  E --> F["When F# complete, build ScoreText as displayed"]
  F --> G["POST /api/game/turn ONCE per turnId"]
  G --> H["Required: gameId or sessionId + playerId + turnId + scoreText"]
  H --> I["GET /api/game/scoreboard?gameId=..."]
  I --> J["Render all players + Turns[10] + totalScore"]
  J --> D
  J --> K["POST /api/game/finish → Completed"]
```

## `turnId` + duplicate

- `F1`,`F2`,...,`F10` **per player**. 
- `turnOrder` is not `playerId`. 
- unique `(game/session,player,turnId)`. 
- only once per `turnId`; duplicate **409**; no silent update; no `F11`. 
- no POST without session/game id + player id + turn id. 
- `ScoreText` string as displayed; simple text. 
- API updates persisted score; frontend scheduling unchanged. 

## Backend layering

```mermaid
flowchart LR
  UI["Vanilla frontend"] --> CTRL["GameController : ControllerBase<br/>DTO only; NO DbContext"]
  CTRL --> SVC["GameService + ScoringService<br/>rules + transaction; API score update"]
  SVC --> REPO["Repositories + UnitOfWork<br/>DbContext ONLY here"]
  REPO --> EF["BowlingDbContext + migrations"]
  EF --> DB["SQLite bowling.db<br/>GameSession / Player / Turn<br/>F1..F10 + ScoreText + unique"]
  DB --> REPO --> SVC --> CTRL --> UI
```

**Repository Pattern; no minimal APIs; no controller `DbContext`; no raw entities; no app implementation.**

## Current app note (not contract conflict)

Current `app.js` renders/turns itself and `submitTurn` currently fires per roll with no ids. **The target above does not require changing current `demo` or turn UI; it requires `live` transport mapping to the contract.** No app edit is made here.
