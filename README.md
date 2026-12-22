# SkillSwap - Student Skill Exchange (full project)

ASP.NET Core MVC (.NET 10), ASP.NET Core Identity, Dapper, SignalR, SQL Server.
Solution: `SkillSwap_Second delieverable.slnx` = web project + `SkillSwap.Tests` (xUnit).

## Run locally

1. Open the `.slnx` in Visual Studio and restore packages.
2. Check `ConnectionStrings:DefaultConnection` in `appsettings.json` (default: `.\SQLEXPRESS`).
3. Run. Identity migrations and `Database/SkillSwap_Schema.sql` are applied at startup; existing data is kept.
   (Manual alternative: set `Database:AutoInitialize` to `false` and run the SQL script in SSMS / Azure Data Studio.)
4. In **Development** an administrator is created from `appsettings.Development.json`:
   `admin@skillswap.local` / `Admin@12345`. **Change this password** (or the file) before sharing the project.
   In production set `AdminSeed__Email`, `AdminSeed__Password` (and optionally `AdminSeed__UserName`) as environment variables.

Run the tests: Test Explorer in Visual Studio, or `dotnet test`.

## Proposal features (all 9 done)

| Proposal feature | Where |
|---|---|
| Registration and university profile (+ optional email verification) | Identity pages, `Home/Profile`; set `Identity:RequireConfirmedEmail=true` and the `Smtp` section to turn verification on |
| Teach / learn skills with category and level | `SkillController`, `Skill` views |
| Search and filters (name, category, department, level, type, **availability**) | `Skill/Index`, `skillSearch.js` |
| Rule-based matching, prefers compatible time slots | `Services/MatchingService.cs`, `Matches/Index` |
| Student profile and skill details (skills, level, availability, ratings) | `Students/Details`, `Skill/Details` |
| Exchange requests (send, accept, decline, cancel) | `RequestsController` |
| Session scheduling and tracking (proposed, scheduled, completed, cancelled) | `SessionsController`, `Services/SessionRules.cs`, `Views/Sessions` |
| Ratings and feedback (1-5 stars + review) | `SessionsController.Rate`, `Services/RatingService.cs` |
| **In-app audio/video calls** for confirmed sessions (WebRTC, signaled through SignalR) | `Hubs/CallHub.cs`, `Sessions/Call`, `wwwroot/js/call.js` |
| Notifications, live without refresh (SignalR) | `NotificationService`, `notifications.js` |
| Role-based access for students and administrators | see Authorization |

## Deliverable checklist

| Item | Where |
|---|---|
| `IRepository<T>` / `Repository<T>` | `Models/Interfaces`, `Models/Repository` (Skill, Notification, ExchangeRequest, LearningPlanItem, AvailabilitySlot, LearningSession, SessionRating) |
| View components | `ViewComponents/` |
| ASP.NET Core Session | learning plan copy in `LearningPlanService` |
| SignalR | `Hubs/`, `NotificationService`, requests/sessions/notifications refresh live |
| Cache | `IMemoryCache`: skills (`SkillRepository`), students (`StudentDirectory`), rating averages (`RatingService`), admin dashboard (`AdminStatsService`, 1 min). Every write clears its entry |
| Authorization | Role-based: `Admin` and `Student` roles (AspNetRoles / AspNetUserRoles). Policy-based: `AdminOnly` (role), `SuperAdmin` (role + claim `AdminLevel=Super`, only the seeded admin may promote/demote admins). Claim-based: `FullName`, `AdminLevel` claims. See `Program.cs` |
| Admin section | `/Admin`: dashboard, users (block / unblock / delete / make admin), skills moderation, ratings moderation |
| Unit tests | `SkillSwap.Tests` (xUnit): matching, call-room rules, session rules, ratings + cache, availability, notifications, learning plan (fake Session), admin rules, user-data cleanup, repository mapping |
| Azure | `AZURE_DEPLOYMENT.md` (App Service + Azure SQL, connecting with SSMS / Azure Data Studio) |

## Roles and security

- Self-registered accounts are `Student`. Admin pages return "Access denied" for students.
- Blocking, deleting or changing the role of a user ends their current login immediately (security stamp is checked on every request); after a role change the user logs in again to get the new role.
- Admins cannot block/delete themselves or the main admin; other admins cannot be deleted from the screen.
- Meeting links must start with http(s); emails of the other student are shown only after a request is accepted (requests) or a session is confirmed.
- All POST actions use anti-forgery tokens; only the people in an exchange can see or change its sessions.

## Sessions and ratings

1. After a request is accepted either student clicks **Plan a session** (topic, date/time in their own time zone, duration, optional meeting link).
2. The other student **confirms** (or either cancels). The proposer cannot confirm their own proposal.
3. After the start time either student marks it **completed**.
4. Both students can rate each other once (1-5 stars + optional comment). The average appears on the student's profile.

## In-app calling

Confirmed sessions get a **Join call** button from 15 minutes before the start until 1 hour after the planned end.
The first student in sees "Waiting for your partner"; the other student gets a live "is calling you" notification with a link.
Mute, camera on/off and End call are on the call page; if the camera is refused the call continues with audio only.
Only the two students of the session can enter the room (one connection each). Audio and video go directly between
the browsers (WebRTC); `CallHub` only relays the connection setup. Needs HTTPS (Azure gives this) or `localhost`.
Public Google STUN servers are used; on very strict networks (some university or mobile networks) a TURN server
would also be needed, which is a paid or self-hosted service and is not included.

## Matching score (out of 100)

Title keyword 50 (or same category 30) + level 20 + mutual swap 20 + shared time slots 5 each (max 10). Ties go to the partner with more shared slots.

## What was not verified here

The code was compiled and its tests run against stand-in packages and an in-memory database, because package download and SQL Server were unavailable. Before submitting, restore packages, run the app against your real SQL Server, run the tests in Visual Studio, and deploy to Azure yourself (needs your Azure account).

## Middleware

Two custom middleware components run before routing and every controller action (see `Program.cs`):
- `SecurityHeadersMiddleware` adds `X-Content-Type-Options`, `X-Frame-Options` and `Referrer-Policy`.
- `RequestLoggingMiddleware` times each page request, logs it, adds an `X-Response-Time-ms` header and
  keeps the last 100 requests for **Admin > Activity**.
