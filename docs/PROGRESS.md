# RigPulse progress

Claude Code updates this file when a step or day is finished. Newest notes at the bottom of each day.

## Status

- Current day: **Day 14 — Observability, Azure OpenAI, hardening** (planned Wed Jan 6)
- Last finished: Day 13 (finished Tue Dec 29)

## Days

- [x] Day 1 — Mac and Azure setup, repo and solution skeleton (done Dec 12)
- [x] Day 2 — Data models and the sensor simulator (done Dec 16)
- [x] Day 3 — PostgreSQL in Docker and EF Core (done Dec 17)
- [x] Day 4 — API endpoints, KPIs and tests (done Dec 18)
- [x] Day 5 — Everything in Docker Compose (v0.1) (done Dec 19)
- [x] Day 6 — ML.NET anomaly analyzer and alerts (done Dec 21)
- [x] Day 7 — Live feed (SignalR) and dashboard shell (done Dec 22)
- [x] Day 8 — Dashboard pages and charts (done Dec 23)
- [x] Day 9 — AI assistant with function calling (Ollama) (done Dec 28)
- [x] Day 10 — AI in the dashboard, full local stack (v0.2) (done Dec 28)
- [x] Day 11 — Terraform: base Azure infrastructure and PostgreSQL (done Dec 29)
- [x] Day 12 — Terraform: Container Apps and jobs (done Dec 29)
- [x] Day 13 — GitHub Actions CI/CD with OIDC (done Dec 29)
- [ ] Day 14 — Observability, Azure OpenAI, hardening
- [ ] Day 15 — README, demo video, v1.0 release

## Notes

- Azure region and the PostgreSQL free-tier check result: see `NOTES.md`.
- Changes to the plan go here with the date.
- Dec 12: Daniel asked for bigger code blocks per step (a whole file or a few related files), still explained block by block.
- Dec 12: Azure region chosen: `canadacentral` (see `NOTES.md`). Day 2 started early.
- Dec 13: `SensorModel` and `FaultKind` live in `RigPulse.Core/Simulation` (not in the Simulator project), so the tests can use them without a new Tests → Simulator reference, following the "pure logic in Core" rule.
- Dec 18: Day 4 done. Endpoints: equipment, runs (create/end/list), readings (POST batch, GET by run with from/to), `/kpis`. `KpiCalculator` in Core with 4 tests (6 tests total). Simulator now has `RigPulseApiClient` (typed HttpClient): starts one run per machine and POSTs a batch every 5 s. Checked live: `/kpis` readingCount grows while the simulator runs.
- Dec 18: Skipped for now: `GET /api/equipment` with the latest reading (roadmap Day 4). Add it when the dashboard needs it (Day 7/8).
- Dec 19: Day 5 done. Dockerfiles (multi-stage, non-root) for Api and Simulator, `.dockerignore`, `api` and `simulator` services in `compose.yaml`. API runs `Database.Migrate()` at startup when `Database:MigrateOnStartup` is true. `depends_on` only waits for the container to START, so `StartRunAsync` retries up to 10 times (3 s apart) until the API is ready. Verified from an empty volume: `/kpis` numbers rise and Scalar works at http://localhost:8080/scalar (compose sets `ASPNETCORE_ENVIRONMENT=Development` for that). Analyzer Dockerfile comes on Day 6 when the project exists.
- Dec 21: Day 6 done. `SpikeDetector` in Core (ML.NET `DetectIidSpike`, confidence 99, history 30) with 3 tests (9 total). Analyzer worker loops every 60 s: active runs, last 300 readings, Vibration and Temperature, skips alerts that already exist (ReadingId + Metric), severity Critical if over the alarm limit. `--once` mode exits after one pass (for the cloud job). API: `GET /api/alerts?from&severity&equipmentId` (enums as text) and `POST /api/alerts/{id}/ack`. Analyzer Dockerfile and `analyzer` service in compose. Verified: 46 alerts, no duplicates, machine 3 has Temperature Warning and Vibration Critical. Note: `Score` equals `Value` for this method, not a strangeness measure.
- Dec 22: Day 7 mostly done, not closed. API: SignalR hub `/hubs/telemetry`, live `readings` on POST, `AlertPublisher` sends `alerts` every 5 s, enums as text on SignalR too. Web (Vite + React + TS, ESLint, Tailwind): `useTelemetry` hook, `MachineCard`, 3 live cards verified. Left: sidebar and routes, connection dot, shadcn/ui and the other packages.
- Dec 22: Day 7 done. Added `react-router`, `Layout` (sidebar, connection dot, one SignalR connection shared through the Outlet context), `Overview` and `ComingSoon` pages. Moved to Day 8: shadcn/ui, TanStack Query and react-markdown (install when first used). Daniel wants every code chunk explained with comments inside the code, and no Tailwind explanations.
- Dec 23: Day 8 code done, not closed (screenshots missing). Pages: Alerts (filters, Acknowledge), Overview (4 KPI tiles, live vibration chart, alert feed, Critical toasts), Equipment (run selector, KPI table, 5 charts with alarm lines and alert dots). API: `?last=N` on run readings. Fixed a Day 7 bug: `AlertPublisher` sorted after projecting, so EF Core failed and live alerts were never sent. Packages: TanStack Query, Recharts, sonner. shadcn/ui not used (plain Tailwind); react-markdown waits for Day 10. To tune later: the analyzer raises about 800 alerts a day.
- Dec 23: Day 8 closed. Daniel moved the two dashboard screenshots to Day 15 (with the README).
- Dec 28: Day 9 done. `RigPulseTools` (4 read-only tools), `POST /api/ask` (500-character limit, 60 s timeout, 10 per minute) and `GET /api/runs/{id}/report`. Verified: "most vibration alerts today" answered Rig Alpha with 71, matching the database, and listed `GetAlerts`. `llama3.2` mislabeled numbers in the report, so C# writes the 4 number lines and the model writes only the advice line. The limits and timeout were not tested.
- Dec 28: Day 10 done. Ask AI page (react-markdown), "Generate report" button, `web/Dockerfile` + nginx template (`nginx-unprivileged`, port 3000), `web` service in Compose. Started from an empty volume, all five containers up. Tagged `v0.2`. After the tag: `llama3.2` picked `GetFleetStatus` and invented alert numbers, fixed by removing alert counts from it, clearer tool descriptions, `GetAlerts` first and `Temperature = 0`. Known limit: in a tie it names only one machine.
- Dec 29: Day 11 done. `infra/`: resource group `rigpulse-rg`, Log Analytics (0.1 GB daily quota), Application Insights (0.1 GB cap), Container Apps environment, PostgreSQL 17 server (B1ms) with database `rigpulse` and firewall rules for Azure services and Daniel's IP (`my_ip` in `local.auto.tfvars`, update it if the IP changes). Verified: server Ready, 4 tables plus migration history and the 3 seeded machines in the cloud DB, `terraform plan` shows no changes. Also deleted an old unrelated VM group (`rg-dw-eia`) that was using about $26 a month of credit.
- Dec 29: Day 12 done. Four public `linux/amd64` images in GHCR (tag `v0.3`). Container apps `rigpulse-api` and `rigpulse-web` (0 to 1 replicas), jobs `rigpulse-analyzer` (every 10 minutes, `--once`) and `rigpulse-simulator` (manual, stops after 30 minutes, so Azure marks it Failed; that is expected). `AI__Provider=None` turns the AI off in the cloud. Azure created the environment in Express mode, which does not support jobs, so an `azapi` PATCH in `container-apps.tf` switches it to `WorkloadProfiles`. Verified: Daniel saw the cards moving at the Azure URL, 1,726 readings for machine 1, 26 alerts, analyzer runs Succeeded, `terraform plan` shows no changes. Left out: managed identity (not needed yet, the images are public and the DB uses a password secret) and the Application Insights connection string (Day 14). Still to confirm: the $5 budget alert.
- Dec 29: Day 13 done. `ci.yml` (build, tests, lint) runs on pull requests and is called by `deploy.yml`, which on every push to `main` tests, builds and uploads the 4 images tagged with the commit id, then updates the 2 apps and 2 jobs. Pushes that only change docs do not deploy. Change to the plan: the school blocks app registrations, so GitHub logs in with OIDC through a managed identity (`infra/identity.tf`, Contributor on `rigpulse-rg` only, `main` branch only). Terraform ignores image changes (`ignore_changes`). First deploys failed with `write_package` until the repo could upload to each GHCR package (Manage Actions access, role Write). Verified: run green, all 4 images in Azure carry the tag of commit `afcd634`, site answers 200, `terraform plan` shows no changes. To tune: the cloud analyzer runs every 10 minutes but reads only the last 300 readings per run (about 5 minutes), so it misses about half.
