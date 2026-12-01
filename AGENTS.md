# AGENTS.md

**Single instruction file:** `D:\loa\itelec\AGENTS.md`. No nested `AGENTS.md`; nothing under `BowlingApi/` overrides this. This file **guides only**; detailed implementation instructions belong in conversation, not appended here.

## Agent mode — no auto-pilot / no completion
- **No agentic auto-pilot.** Do not autonomously implement, scaffold, edit, delete, migrate, commit, push, deploy, or “finish” anything.
- **Guide only by default:** inspect read-only, explain, propose steps, preserve conflicts; make **no product edits** unless the user explicitly asks in the current turn.
- Even when implementation is requested, **stop for explicit apply/confirmation** for each slice; **do not mark tasks/plans complete**; do not claim done unless asked to assess and verified.
- **Do not create worktrees/clone**, run migrations, trust/delete `bin/`,`obj/`,`.idea/`, DB artifacts, or edit generated files unless explicitly asked.

## Repository
- Not a git repo. Root vanilla **HTML/CSS/JS** frontend: `index.html`, `app.js`, `styles.css`; **no JS framework; don’t modify frontend unless task says**.
- Backend scaffold `D:\loa\itelec\BowlingApi`: **.NET 8 `net8.0`**, `Microsoft.NET.Sdk.Web`, **controller-based `ControllerBase`, NOT minimal APIs**, `AddControllers()` + `MapControllers()`, `Nullable=enable`, `ImplicitUsings=enable`.
- Currently no backend controllers/`BowlingDbContext`/repositories/migrations/scoring implementation; bare-minimum entities in `BowlingApi/Data` + DTOs in `BowlingApi/DTO` only; no test project. `Microsoft.EntityFrameworkCore.Sqlite` **`8.0.*`**; don’t restore EF Core 11 on net8.
- Frontend `demo` no API; `live` `submitTurn`/`fetchLiveScoreboard`; `API_BASE_URL`; current placeholders differ from full live contract.

## Architecture
- `Controllers/` → `Services/` → **Repository Pattern** → **EF Core SQLite**. 
- **`DbContext` only in repositories/UnitOfWork; NEVER in controllers**; controllers inject repositories/application services; no `DbSet`/raw SQL/scoring in controllers; `SaveChangesAsync` not controller.
- `IGameRepository`,`IPlayerRepository`,`ITurnRepository`,`IUnitOfWork`; `AddScoped`; transactions; `CancellationToken`.
- `Data/` internal entities `BowlingApi.Data`; `DTO/` `BowlingApi.DTO`; sanitized DTOs; no raw entities. `Controllers` no DbContext.
- SQLite `Data Source=bowling.db`, `ConnectionStrings:DefaultConnection`, `UseSqlite`; **EF Core migrations**, not production `EnsureCreated`; don’t edit DB/artifacts.
- Routes `[Route("api/[controller]")]`; `https://localhost:8000/api/{controller}`; launch `https://localhost:8000`. 
- Current `Program.cs` has no EF/CORS yet. 

## Contract / game invariants
- **`gameId/sessionId` required**; stable `playerId`; `turnOrder` separate; `turnId=F1..F10`; `turnNumber=frameNumber`; `mode`. 
- Frontend player turns remain unchanged; **`live` first creates a game session**, then sends `gameId/sessionId`, `playerId`, `turnId`, scores **as displayed UI**; scores saved simple text; **cannot POST turn without game/session id + player id + turn id**; **only once per `turnId`**; **API owns logic updating turn score**. 
- Live target `POST /api/game/start`, `POST /api/game/turn`, `GET /api/game/scoreboard?gameId={gameId}`, `POST /api/game/finish`; no `/roll`. 
- **10 recorded turns/frames per player**; `Turns` length **10**; `turnId F1..F10`; unique `(game/session,player,turnId)`; no duplicate/out-of-order; no extra; no client total trust. Simple-text `ScoreText`. 
- Latest scores **all players current game**; no client total trust; per-player scoring. Detailed beginner guide `docs/INSTRUCTIONS.md`. 
- **2–6 players** current frontend/backend target; single active game `InProgress`/`Completed`; scaffold no implementation. 
- Standard bowling **F1–9 max2; F10 max3; min2 F10; strike X; spare /; open; no-score 0; `0→10` spare; `0` first not spare; roll2≤remaining; `KnockedPins 0..10`; incomplete trailing not scored; F10 max30; perfect 300**. F10 spare+1/strike+2; pins reset; no beyond. 
- Scheduling per-player-frame round-robin **P1 F1 complete→P2 F1→P1 F2**, not P1-all-then-P2. 
- `200/201/400/404/409`, active lock/duplicate/out-of-turn; no app status implementation claimed. 

## Verification
`BowlingApi`: `dotnet restore`, `dotnet build`, `dotnet run --urls https://localhost:8000`; `dotnet test` only with test project; `dotnet dev-certs https --trust`. EF add Design/Tools `8.0.*`, `dotnet ef migrations add`, `database update`. **No verified `dotnet test`, migrations, endpoints, or backend implementation** in current scaffold. Build artifacts `bin/`,`obj/`,`.idea/`,`bowling.db` ignored.
