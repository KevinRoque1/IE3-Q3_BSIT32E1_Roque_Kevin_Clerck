# Bowling API — Beginner-Friendly Implementation Guide

> **Goal:** build a **.NET 8 controller Web API** + **EF Core SQLite** backend for a vanilla-JS bowling app.  
> **Frontend is not edited by this guide.** `demo` stays no-API. `live` adds session creation + sending saved turns.  
> **Only one `AGENTS.md`:** `D:\loa\itelec\AGENTS.md`. This file is `docs/INSTRUCTIONS.md`.  
> **No app code is implemented by this guide.** Follow steps; verify; ask for clarification rather than guessing.

---

## Current state (read first)

- **`demo` mode works as-is** (local scoring, no API calls).
- **`live` mode is intentionally incomplete:** no backend endpoints exist; frontend placeholders (`API_BASE_URL`, `submitTurn`, `fetchLiveScoreboard`) point to nothing. **This is by design — you must build them.**
- **`docs/INSTRUCTIONS.md` is the authoritative contract.** If `app.js` or `index.html` say "TBD" or not final, ignore those comments; follow this document.
- **Backend must implement scoring logic (`ScoringService`). This is NOT a CRUD-only exercise.** The API validates `ScoreText`, computes `TotalScore`, prevents duplicates/out-of-order, and does not trust client totals.

---

## 1. Bowling rules (read this first)

You are building the **backend for a standard ten-pin bowling game** played by **2–6 players**. The frontend (vanilla JS) already handles UI, pin selection, turn display, and turn scheduling. **Your job is to store turns and compute scores correctly** — you must never trust a client-supplied total.

### Basic rules
- A game has **10 frames** (`F1` … `F10`). Each player records exactly **10 turns**, one per frame.
- In each frame a player rolls **up to 2 pins**, except the 10th frame where a strike or spare grants a bonus roll (up to 3 rolls).
- **A turn = one frame.** The frontend tells the backend `turnId` (`F1`…`F10`) and a `scoreText` like `"X"`, `"7 3"`, or `"0 /"`.
- The backend must **validate** the `scoreText` against the rules and **compute** the `TotalScore` itself — the client's total is only a display value.

### Frames 1–9
| Type | Rolls | Display | Example `ScoreText` |
|---|---|---|---|
| Open frame | `a + b` where `a + b < 10` | numbers | `"7 3"`, `"0 5"`, `"9 0"` |
| Spare | `a` then `b` where `a + b = 10` | `a /` | `"7 /"`, `"0 /"`, `"9 /"` |
| Strike | `10` on roll 1 | `X` | `"X"` |

- **Open:** score `a + b`.
- **Spare:** score `10 + (result of the next single roll)`.
- **Strike:** score `10 + (next two rolls)`.
- A spare or strike **resets the pins** to 10 for the next roll; the next frame starts fresh with a full rack.
- An incomplete frame is **not scored yet** — its scoreboard DTO `scoreText` is `" "`.

### Frame 10 (final turn)
| Situation | Rolls | Example `ScoreText` |
|---|---|---|
| Open (no pins up in roll 1) | 2 rolls max | `"5 3"` |
| Spare (`a` then `b`, `a + b = 10`) | 3 rolls | `"5 / 7"` |
| Strike (roll 1 = `10`) | 3 rolls | `"X 5 3"`, `"X X X"` |
| Bonus rolls reset to 10 pins each | — | — |

- Max **3 rolls** in frame 10; min **2 rolls**.
- A strike in frame 10 grants **2 bonus rolls**; a spare grants **1 bonus roll**; each bonus roll starts from a full rack of 10 pins.
- Perfect game = **300** (12 rolls of strikes). A complete game never exceeds **300**. No single frame can add more than **30** to the running total (the largest single-frame contribution is a 9th-frame strike followed by two 10th-frame strikes), which is where the "30" figure comes from. Note: the `Turn` entity stores only `ScoreText` (simple text), **not** a per-turn score. `TotalScore` is computed **per player** and appears in the scoreboard DTOs, not on `Turn`.
- **`0` then `10` is a spare**, never a strike. First roll `0` can never be a spare by itself.

### `scoreText` canonical form
The **frontend** produces `scoreText` via `frameRollLabels(...)`. The **backend** parses and validates it. See the canonical table in §3 "Score text".

### Invariants (these are your constraints)
- Exactly **2–6 players**, each records exactly **10 turns** (`F1`–`F10`).
- Unique `(gameId/sessionId, playerId, turnId)` — no duplicate `turnId`.
- `turnId`s are **per player**; `F10` max 3 rolls, min 2.
- `0→10` is a spare; `0` first roll is never a spare by itself.
- Roll 2 pins ≤ remaining pins; `ScoreText` string; API owns all scoring.
- Scheduling is **per-player-frame**: `P1 F1 complete → P2 F1 → … → P1 F2`. Never `P1` all 10 frames then `P2`.
- **No client total trust.** `TotalScore` is computed by `ScoringService`, never copied from the request.

---

## 2. What you have already

### Frontend (do not change its turn behavior)
- `D:\loa\itelec\index.html`, `app.js`, `styles.css`; no JS framework. 
- `index.html`: player count **2–6**, names, `demo`/`live`, start, scoreboard, strike + `0–9`, `F1..F10`. 
- `app.js`: `startGame`, `submitRoll`, `sessionInfo`, `advanceTurn`, `renderScoreboard`, `calculateTotalScore`, `submitTurn`. 
- `demo`: no API. 
- `live`: currently **not fully wired**. `API_BASE_URL`, `submitTurn`, `fetchLiveScoreboard` placeholders; `TODO(api)`. 
- `submitTurn` currently sends **per roll** + no ids. **This guide defines a target contract; you must wire `live` separately without changing turn/scoring UI.** 

### Backend scaffold `D:\loa\itelec\BowlingApi`
- `.NET 8`, `net8.0`, `Microsoft.NET.Sdk.Web`, `ControllerBase`, **not minimal APIs**, `AddControllers`, `MapControllers`, `https://localhost:8000`. 
- `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`. 
- `Microsoft.EntityFrameworkCore.Sqlite` **`8.0.*`**; `Data Source=bowling.db`. 
- `Controllers/`, `Data/`, `DTO/`. 
- `Microsoft.EntityFrameworkCore.Design/Tools`, `dotnet-ef`, `BowlingDbContext`, repositories, migrations, controllers, services are **not implemented yet**. 
- `appsettings.json` `ConnectionStrings:DefaultConnection`. 
- no test project. `dotnet build` currently succeeds; no tests/endpoints/DB claim. 

### Bare-minimum shapes already created
**`Data/`**
- `GameSession`: `GameSessionId`, `Status`, `Players`, `Turns`. 
- `Player`: `PlayerId`, `GameSessionId`, `GameSession`, `Name`, `TurnOrder`, `Turns`. 
- `Turn`: `TurnId` `F1..F10`, `GameSessionId`, `PlayerId`, `Player`, `TurnNumber`, `ScoreText`. 

**`DTO/`**
- `RegisterPlayersRequest`, `StartGameResponse`, `RecordTurnRequest`, `ScoreboardResponseDto`, `PlayerDto`, `ScoreboardPlayerDto`, `TurnDto`. 

These shapes are a starting point; add validation/EF config later.

---

## 3. Contract decisions for this repo

### Frontend behavior
- **2–6 players**; names nonempty; **randomized `turnOrder` 1..N**. 
- **Player turns stay frontend.** No backend rescheduling. 
- **P1 F1 complete → P2 F1 → ... → P1 F2**; not P1-all-then-P2; not per-roll round-robin. 
- `demo` no API. `live` only adds API transport. 
- score display/rendering unchanged. 

### API base

**Backend serves at `https://localhost:8000/api`.** 

- Port: **8000**, protocol: **HTTPS** (use `dotnet dev-certs https --trust`).
- `[Route("api/[controller]")]` on controllers produces `/api/game/...`.
- `launchSettings.json` profiles `https://localhost:8000`.
- Run with: `dotnet run --urls https://localhost:8000`.

**Frontend `API_BASE_URL` note:** the current `app.js` appends `/api/game/...` itself. Set `API_BASE_URL = "https://localhost:8000"` (origin-only) so that `API_BASE_URL + "/api/game/..."` resolves to `https://localhost:8000/api/game/...`. Do **not** set it to `.../api` or you will get `/api/api/game/...`.

### Endpoints
- `POST /api/game/start`
- `POST /api/game/turn`
- `GET /api/game/scoreboard?gameId={gameId}` (`sessionId` alias)
- `POST /api/game/finish`

No `/roll`. 

### Session + ids
- **Create game session first** via `POST /api/game/start`. 
- `gameId` canonical; `sessionId` alias. **Exactly one of `gameId` or `sessionId` must be supplied on POST turn, GET scoreboard, and POST finish.** Supplying both non-null → reject `400`. Supplying neither → reject `400`.
- Stable **`playerId`** (`Guid`). Not `turnOrder`, not `playerName`, not numeric. `Guid.Empty` is invalid — treat as missing.
- `turnOrder` context for scheduling display; **backend must NOT reschedule**. Frontend owns turn order (`P1 F1 complete → P2 F1 → ... → P1 F2`).
- **Cannot POST turn without a valid `gameId`/`sessionId`, `playerId`, and `turnId`.** 

### Turn id
- `turnId` = **`F1`, `F2`, ..., `F10` per player.** 
- `turnNumber` = 1..10 — the numeric equivalent of `turnId` (F1 = 1, F2 = 2, … F10 = 10). `turnId` and `turnNumber` describe the same frame; both are present so the UI can display `F1`…`F10` while the API can also reason about the order. 
- **one POST per `turnId`.** 
- unique `(game/session id, playerId, turnId)`. 
- **only once can a user post a turn id; duplicate no silent update.** no F11. 
- no missing ids; unknown ids; no out-of-order; no extra. 

### Score text — canonical grammar

**`ScoreText` is a simple string representing the display state of a completed turn.** 
API parses and validates it; UI uses `frameRollLabels(...)` for this value.  
If the turn is **not yet complete**, return `" "` (single space) in scoreboard DTO only — never POST incomplete turns.

| Frame situation | Canonical `ScoreText` |
|---|---|
| Strike (F1–F9, roll 1 = 10) | `X` |
| Open (F1–F9, e.g., 7+3) | `a b`, e.g. `7 3`, `9 0`, `0 0` |
| Spare (F1–F9, e.g., 7 then 3 to make 10) | `a /`, e.g. `7 /`, `0 /`, `9 /` |
| `0` first roll then `10` second roll | **spare** — canonical `0 /` (not `"0 10"`, not strike) |
| Incomplete scoreboard turn (returned in GET, never POSTed) | `" "` (single space) — the UI renders this as an empty cell, so the scoreboard DTO returns a single space |
| F10 open (a+b, no extra) | `a b` |
| F10 spare (a/ then bonus roll c) | `a / c` |
| F10 strike (X then two bonus rolls b, c) | `X b c`, or `X b` if game not yet finished |

Rules:
- Uppercase `X` for strike. Numeric digits for roll values separated by a single space.
- `/` for spare on the **second** roll only (first roll cannot be `/`).
- `0` first roll is never a spare by itself; only `a /` where `a + next_roll = 10`.
- `KnockedPins` (int 0..10) is separate from `ScoreText`; POST sends `scoreText`, not pins.

### Status
`InProgress`, `Completed`. Original `"In Progress"` note superseded. Single active game if implementing lock. 

### Scoreboard
`GET` returns **all current players** + **`Turns` length 10** + computed `TotalScore`. 

### POST `/api/game/turn` required minimum

Supply **exactly one** of `gameId` or `sessionId` (not neither, not both non-null).

```json
{
  "gameId": "00000000-0000-0000-0000-000000000001",
  "sessionId": null,
  "playerId": "00000000-0000-0000-0000-000000000002",
  "turnId": "F1",
  "scoreText": "X"
}
```

Requirements:
- `gameId` **or** `sessionId` (Guid, non-empty) — exactly one must be provided.
- `playerId` — stable Guid from `POST start`; not `turnOrder`, not name.
- `turnId` — `F1` through `F10`; no `F0`, no `F11`.
- `scoreText` — canonical form per the ScoreText table above; **one POST per completed turn only**.
- No `turnNumber`, `outcome`, `knockedPins`, `eventId`, etc. sent as part of the contract payload. Those are UI metadata.

### `POST /api/game/start` minimum
```json
{ "players": ["Alice", "Bob"] }
```
Response minimum:
```json
{
  "gameId": "00000000-0000-0000-0000-000000000001",
  "sessionId": "00000000-0000-0000-0000-000000000001",
  "status": "InProgress",
  "players": [
    { "playerId": "00000000-0000-0000-0000-000000000002", "name": "Alice", "turnOrder": 1 },
    { "playerId": "00000000-0000-0000-0000-000000000003", "name": "Bob", "turnOrder": 2 }
  ]
}
```

### `GET /api/game/scoreboard?gameId=...` minimum shape
```json
{
  "gameId": "00000000-0000-0000-0000-000000000001",
  "sessionId": "00000000-0000-0000-0000-000000000001",
  "status": "InProgress",
  "players": [
    {
      "playerId": "00000000-0000-0000-0000-000000000002",
      "playerName": "Alice",
      "turnOrder": 1,
      "totalScore": 0,
      "turns": [
        { "turnId": "F1", "turnNumber": 1, "scoreText": " " },
        { "turnId": "F2", "turnNumber": 2, "scoreText": " " }
      ]
    }
  ]
}
```
Return 10 `turns` per player in real output (example shortened). No raw entity. 

### `POST /api/game/finish`
Request: `{ "gameId": "...", "sessionId": null }` — same exactly-one-id rule as turn POST. No `playerId`, no `turnId`.  
Response: mark session `Completed`; return updated scoreboard or `200 OK`. Unknown game → `404`; missing id → `400`.

---

## 4. How it fits together — user stories & sequence (read before coding)

The shapes above are only useful if you can see the **end-to-end conversation** between the frontend and your backend. This section gives you **user stories** (the "why") and a **sequence diagram** (the "how") so you understand how `gameId`/`sessionId`, `playerId`, and `turnId` move between calls.

### User stories
> - As a **player**, I want to start a game so that I get a shared `gameId`/`sessionId` and my stable `playerId`.
> - As a **player**, when I finish a frame I want to POST my `turnId` and `scoreText` once so the backend records it.
> - As a **player**, I want to see the live scoreboard for every player so I can see the current `TotalScore`.
> - As a **player**, I want the backend to reject duplicate, out-of-order, or invalid turns instead of silently accepting them.
> - As a **player**, when everyone finishes I want to call `POST /api/game/finish` so the game is marked `Completed`.

### Key idea: IDs flow from start → turn → scoreboard → finish
- `POST /api/game/start` is the **only** call that *creates* the session and hands back a `gameId`/`sessionId` and each player's stable `playerId`.
- **Every later call carries `gameId`/`sessionId`** (exactly one) so the backend knows which game you belong to.
- **`POST /api/game/turn` also carries your `playerId` and `turnId`** — that's how the backend finds *which player's frame* you're recording.
- `GET /api/game/scoreboard` and `POST /api/game/finish` only carry `gameId`/`sessionId` (no `playerId`/`turnId`) because they are **game-wide**, not player-specific.

### Sequence diagram
```
Frontend (live UI)                    Backend API                 Storage
   |                                    |                           |
   |-- POST /api/game/start ------------>|                           |
   |     { players: ["A","B"] }         |                           |
   |<-- 201 { gameId, sessionId,       |                           |
   |       players:[{playerId, name,   |                           |
   |                 turnOrder}] }      |                           |
   |                                    |                           |
   |  (player A finishes F1)            |                           |
   |-- POST /api/game/turn ------------->|                           |
   |     { gameId,                     |                           |
   |       playerId, turnId:"F1",      |                           |
   |       scoreText:"X" }              |  ScoringService validates   |
   |<-- 200 OK                          |  + computes TotalScore      |
   |                                    |                           |
   |  (player B finishes F1)            |                           |
   |-- POST /api/game/turn ------------->|                           |
   |     { sessionId,                   |                           |
   |       playerId, turnId:"F1",       |                           |
   |       scoreText:"7 3" }            |                           |
   |<-- 200 OK                          |                           |
   |                                    |                           |
   |-- GET /api/game/scoreboard?gameId=...>                          |
   |<-- 200 { players:[{playerId,       |                           |
   |         turns:[F1..F10],           |                           |
   |         totalScore}] }             |                           |
   |                                    |                           |
   |  (everyone done)                   |                           |
   |-- POST /api/game/finish ----------->|                           |
   |     { gameId }                     |  mark session Completed     |
   |<-- 200 OK (final scoreboard)       |                           |
```

### What the diagram tells you
1. **The session is created once.** You cannot POST a turn without first calling `POST /api/game/start` and capturing its `gameId`.
2. **Id routing is deliberate:** turn calls carry `playerId` + `turnId`; scoreboard/finish carry only `gameId`/`sessionId`.
3. **`sessionId` is an alias for `gameId`.** The diagram uses `sessionId` on one turn to show either works — but use **exactly one** per call.
4. **One POST per `turnId`.** A duplicate or out-of-order POST must be rejected (`400`/`404`/`409`), not silently updated.
5. **`TotalScore` comes from the backend** in the `GET` response — never copy it from the request body.

---

## 5. Architecture in plain language

```text
vanilla frontend (turns + display unchanged)
        |
        | HTTP JSON; demo no API; live session + ids + ScoreText
        v
GameController : ControllerBase       # HTTP + DTO only; NO DbContext
        |
        v
GameService                           # rules + workflow + transaction
        |
        v
ScoringService                        # pure bowling score logic
        |
        v
Repositories + UnitOfWork             # DbContext ONLY here; SaveChanges; no raw return
        |
        v
BowlingDbContext                      # EF Core model
        |
        v
SQLite bowling.db
```

**Repository Pattern:** controllers don’t query EF. `DbContext` not in controller. `IGameRepository`, `IPlayerRepository`, `ITurnRepository`, `IUnitOfWork`. `AddScoped`. Transactions for multi-step POST. DTO no raw entity. 

---

## 6. EF Core + SQLite basics

### `Data/`
`GameSession`, `Player`, `Turn`. `Guid`, `string`, `int`, nullable navs, `List`. **Not raw `ScoreText` total-only; simple text.** 

### `BowlingDbContext`
Inherit `DbContext`. `DbSet<GameSession>`,`DbSet<Player>`,`DbSet<Turn>`. `OnModelCreating`. Registered **scoped**. Not controller. 

### EF constraints
PK; FK; required; max length; `Restrict`; `TurnNumber 1..10`; `TurnId F1..F10`; **unique `(GameSessionId,PlayerId,TurnId)`**; unique `(GameSessionId,PlayerId,TurnNumber)`; `ScoreText` string. 

### SQLite
`ConnectionStrings:DefaultConnection=Data Source=bowling.db`. `UseSqlite`. **EF Core migrations.** No editing `bowling.db`, `bin`, `obj`. No production `EnsureCreated`. 

### Packages/tool
```powershell
# Add EF Core packages
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.0.*
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 8.0.*

# Install the EF CLI tool (separate from the NuGet packages)
dotnet new tool-manifest --force
dotnet tool install dotnet-ef --version 8.*

# Verify
dotnet ef --version   # should show 8.x
```

**Note:** `Microsoft.EntityFrameworkCore.Tools` is a library package; it is **not** the `dotnet-ef` CLI tool. Install the CLI separately with `dotnet new tool-manifest` + `dotnet tool install dotnet-ef`. If you prefer global install instead: `dotnet tool install --global dotnet-ef --version 8.*`.

---

## 7. Numbered steps

### Step 0 — prerequisites
Install **.NET 8 SDK**; `dotnet dev-certs https --trust`; `cd D:\loa\itelec\BowlingApi`; `dotnet restore`; `dotnet build`. 

### Step 1 — verify scaffold + shapes
No `DbContext`; no controller yet. No user work overwritten. 

### Step 2 — `BowlingDbContext`
`Data/BowlingDbContext.cs`. `DbSet`. `OnModelCreating`. 

### Step 3 — SQLite + DI + CORS
`AddDbContext<BowlingDbContext>(o => o.UseSqlite(cfg => cfg.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")))`. Add repos/services `AddScoped`. `AddControllers`, `MapControllers`. 

**CORS:** add `AddCors()` + `UseCors(policy => policy.WithOrigins("https://localhost:44333").AllowAnyMethod().AllowAnyHeader())` (adjust origin to your frontend serve port). Place `UseCors` **before** `UseAuthorization`. Frontend origin must match — mismatched origin causes CORS errors, not 404s.

### Step 4 — migrations
```powershell
dotnet ef migrations add InitialCreate --project . --startup-project .
dotnet ef database update --project . --startup-project .
dotnet ef migrations list --project . --startup-project .
```
Inspect generated migration + SQL. `bowling.db`. 

### Step 5 — repositories
`IGameRepository`,`IPlayerRepository`,`ITurnRepository`,`IUnitOfWork`. Implement EF internally. `SaveChangesAsync`. No controller `DbContext`. Transaction. Unique backstop. `CancellationToken`. 

### Step 6 — scoring service
Pure `IScoringService`. Parse/validate `ScoreText`. Standard rules. No DB. No controller scoring. 

### Step 7 — `GameService`
Start session + 2–6 players + `TurnOrder` + **create `F1..F10` per player**. Submit turn once. Validate ids/order/score. Update `ScoreText`. Transaction. Return DTO. Finish. 

### Step 8 — `GameController`
`ControllerBase`, `[ApiController]`, `[Route("api/[controller]")]`, DI `IGameService`. `POST start`,`POST turn`,`GET scoreboard`,`POST finish`. `async`,`CancellationToken`. `200/201/400/404/409`. No `DbContext`. No scoring. 

### Step 9 — wire `live` separately
**Backend first, then frontend.** Backend must pass all acceptance checks in Section 10 before touching frontend.

`POST /api/game/start` → capture returned `gameId`, `sessionId`, each player's `playerId` (Guid), `turnOrder`. Store locally in UI.  
On completed `F#`, call `POST /api/game/turn` **once** with canonical `scoreText` from `frameRollLabels(...)`, valid `playerId` (Guid, not turnOrder), and `turnId` (`F1`..`F10`).  
Call `GET /api/game/scoreboard?gameId=...` after turns; map returned `turns[10]` + `scoreText` + `totalScore`; render.  
`POST /api/game/finish` when all players complete.  

**Critical notes for live wiring:**
- Use `player.playerId` (Guid) — **not** `player.turnOrder` as `playerId`.
- Call `submitTurn` only on frame completion, not per roll.
- On `400/404/409` from API: do NOT advance turn or mutate local rolls; show error. Only advance after confirmed success.
- Disable submit button while request is in-flight to prevent double-submits.
- Map `ScoreboardPlayerDto` fields correctly: `playerName`, `turnOrder`, `totalScore` (computed by API, not client), `turns` (length 10).
- **Do NOT alter** `demo`, turn scheduling logic, scoring UI, or pin input behavior. `demo` must remain unchanged.

### Step 10 — verify backend before touching frontend

**Acceptance checklist (backend only — all must pass):**

1. `POST /api/game/start` with 2–6 nonempty names → `201`, returns `gameId`, `sessionId`, players with `playerId(Guid)` + `name` + `turnOrder(1..N)`. No raw entity in response.
2. `GET /api/game/scoreboard?gameId=...` (or `?sessionId=...`) → `200`, all current players, each with 10 `turns` (`F1..F10`, `scoreText=" "`), `totalScore=0`, `playerName`. No raw entity.
3. `POST /api/game/turn` with valid `gameId` + `playerId(Guid)` + `turnId(F1)` + canonical `scoreText` (e.g., `"X"`) → `200`; `Turns[1]` updated, scoreboard reflects new `totalScore`.
4. **ID rules:** missing `gameId`+`sessionId` → `400`; both non-null → `400`; `Guid.Empty` → treat as missing. Missing `playerId`/`turnId` → `400`. Unknown id → `404`.
5. **Duplication/order:** duplicate `turnId` for same game+player → `409`. Out-of-order (`F2` before `F1`) → `409`. No `F0`, no `F11` → `400`. Extra frames → rejected.
6. **Score validation:** invalid `scoreText` (wrong format) → `400`. `0→10` spare recognized correctly. `STRIKE=10`. Roll2 > remaining pins → `400`.
7. **Scoring service:** pure logic; parses `scoreText`, applies standard bowling rules; returns computed `TotalScore`; no DB access; no controller dependency.
8. **F10 rules:** max 3 / min 2 rolls; strike→+2 bonuses (pins reset); spare→+1 bonus (pins reset); open→no extra; total ≤ 30; perfect = 300.
9. `POST /api/game/finish` with valid id → marks `Completed`; unknown → `404`; missing → `400`.
10. No `DbContext` in controller. No raw entities returned. EF migrations applied (not `EnsureCreated`). CORS configured for frontend origin. HTTPS working (`dotnet dev-certs https --trust`).

**Do NOT proceed to frontend wiring until all 10 checks pass.** 

```powershell
dotnet restore
dotnet build
dotnet run --urls https://localhost:8000
# Run the acceptance checks with a tool like Postman, curl, or httpie
```

---

## 8. HTTP statuses + debugging

- `200` read/update success; `201` session created; `400` malformed/missing/invalid score/player count; `404` unknown game/player/turn; `409` duplicate `turnId`, out-of-order, active-game lock. 
- `ProblemDetails` later. 
- **Build:** `dotnet restore`,`dotnet build`,`dotnet run`. 
- **EF:** migration not applied; EF8 not EF11; `UseSqlite`; `AddDbContext`; `DbUpdateException`; unique; transaction rollback. 
- **DI:** no controller `DbContext`; `AddScoped`. 
- **HTTP:** no endpoint→route/`MapControllers`; wrong port; CORS; HTTPS. 
- **Async:** `await`,`CancellationToken`. 
- **No test claim** without `dotnet test`. 

---

## Glossary

- **game session:** `GameSession` + `gameId/sessionId`. 
- **player:** `Player` + stable `playerId`; `turnOrder` scheduling. 
- **turn/frame:** `F1..F10`, `TurnNumber`; **10 per player**. 
- **roll/session:** inside a frame; strike/spare affect number; not a replacement for `turnId`. 
- **`ScoreText`:** simple displayed string per the canonical table in §3 "Score text". Never trust client total — API computes `TotalScore`. 
- **`TurnOrder`:** randomized order, not `playerId`. 
- **`demo`/`live`.** 

**No `AGENTS.md` nested; no app implementation here.**
