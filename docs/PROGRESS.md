# RigPulse progress

Claude Code updates this file when a step or day is finished. Newest notes at the bottom of each day.

## Status

- Current day: **Day 5 — Everything in Docker Compose (v0.1)** (planned Fri Dec 18)
- Last finished: Day 4 (finished Fri Dec 18)

## Days

- [x] Day 1 — Mac and Azure setup, repo and solution skeleton (done Dec 12)
- [x] Day 2 — Data models and the sensor simulator (done Dec 16)
- [x] Day 3 — PostgreSQL in Docker and EF Core (done Dec 17)
- [x] Day 4 — API endpoints, KPIs and tests (done Dec 18)
- [ ] Day 5 — Everything in Docker Compose (v0.1)
- [ ] Day 6 — ML.NET anomaly analyzer and alerts
- [ ] Day 7 — Live feed (SignalR) and dashboard shell
- [ ] Day 8 — Dashboard pages and charts
- [ ] Day 9 — AI assistant with function calling (Ollama)
- [ ] Day 10 — AI in the dashboard, full local stack (v0.2)
- [ ] Day 11 — Terraform: base Azure infrastructure and PostgreSQL
- [ ] Day 12 — Terraform: Container Apps and jobs
- [ ] Day 13 — GitHub Actions CI/CD with OIDC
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
