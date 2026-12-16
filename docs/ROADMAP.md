# RigPulse roadmap: Dec 14 to Jan 7

15 working days of about 5 hours each (about 73 hours), with Jan 9 and 10 as buffer. Weekends, Dec 24–25 and Dec 31–Jan 1 are off or catch-up. Flight to Dallas leaves at 01:30 on Jan 8, so Jan 7 is a short day.

Each day: a goal, the steps in order, and a "Done when" check.

## Notes that apply to every day

- **Database cost:** Microsoft documents 750 hours a month of B1MS plus 32 GB storage free for 12 months on the Azure free account. It's not confirmed for Azure for Students; see the Day 1 check in `NOTES.md`. If it isn't free, stop the server whenever you're not demoing (a stopped server has no compute charge, storage still counts, and it restarts by itself after 7 days).
- **Azure for Students regions:** only about five allowed regions. Use the one in `NOTES.md` for everything.
- **Apple silicon:** all local images run natively on arm64, but Azure Container Apps runs linux/amd64, so cloud images are built with `--platform linux/amd64` or in GitHub Actions.

---

## Week 1: Dec 14 to 18

### Day 1, Mon Dec 14: Mac and Azure setup, repo and skeleton (DONE Dec 12)

Goal: every tool installed, Azure for Students active, an empty solution that builds on GitHub.

1. `uname -m` → `arm64` means Apple silicon.
2. `brew --version`; install Homebrew from brew.sh if missing.
3. Tools:
   ```bash
   brew install git gh node azure-cli ollama
   brew tap hashicorp/tap && brew install hashicorp/tap/terraform
   brew install --cask docker visual-studio-code
   ```
4. Open Docker Desktop once; Settings > Resources: 4 CPUs, 8 GB memory if the Mac has 16 GB or more.
5. `brew services start ollama`, then `ollama pull llama3.2`.
6. VS Code extensions:
   ```bash
   code --install-extension ms-dotnettools.csdevkit
   code --install-extension ms-azuretools.vscode-containers
   code --install-extension ms-ossdata.vscode-pgsql
   code --install-extension hashicorp.terraform
   code --install-extension github.vscode-github-actions
   code --install-extension dbaeumer.vscode-eslint
   code --install-extension esbenp.prettier-vscode
   ```
7. `dotnet tool install --global dotnet-ef`; reopen Terminal; `dotnet ef --version`.
8. Activate Azure for Students; `az login`; `az account show` says Azure for Students.
9. Portal: Policy > Assignments > Allowed resource deployment regions → pick one region, write it in `NOTES.md`.
10. Portal: Free services → is Azure Database for PostgreSQL flexible server listed? Note it in `NOTES.md`.
11. `gh auth login` (HTTPS, browser).
12. Solution:
    ```bash
    mkdir rigpulse && cd rigpulse && git init
    dotnet new gitignore
    dotnet new sln -n RigPulse
    dotnet new classlib -n RigPulse.Core -o src/RigPulse.Core
    dotnet new classlib -n RigPulse.Data -o src/RigPulse.Data
    dotnet new webapi -n RigPulse.Api -o src/RigPulse.Api
    dotnet new worker -n RigPulse.Simulator -o src/RigPulse.Simulator
    dotnet new worker -n RigPulse.Analyzer -o src/RigPulse.Analyzer
    dotnet new xunit -n RigPulse.Tests -o tests/RigPulse.Tests
    dotnet sln add src/*/*.csproj tests/*/*.csproj
    dotnet add src/RigPulse.Data reference src/RigPulse.Core
    dotnet add src/RigPulse.Api reference src/RigPulse.Core src/RigPulse.Data
    dotnet add src/RigPulse.Analyzer reference src/RigPulse.Core src/RigPulse.Data
    dotnet add src/RigPulse.Simulator reference src/RigPulse.Core
    dotnet add tests/RigPulse.Tests reference src/RigPulse.Core src/RigPulse.Api
    dotnet build
    ```
13. One-line `README.md`, `git add . && git commit -m "Solution skeleton"`, `gh repo create rigpulse --public --source . --push`.
14. `code .` and let C# Dev Kit load the solution.

**Done when** `dotnet build` shows 0 errors, the repo is on GitHub, `az account show` says Azure for Students, and the region is in `NOTES.md`.

### Day 2, Tue Dec 15: data models and the simulator

Goal: a console worker that streams realistic fake readings for 3 machines, with faults.

1. In `src/RigPulse.Core/Models`, write four classes:
   - `Equipment` (Id, Name, Type)
   - `Run` (Id, EquipmentId, StartedAt, EndedAt nullable)
   - `Reading` (long Id, RunId, Timestamp as `DateTimeOffset`, Rpm, Torque, WeightOnBit, Vibration, Temperature as `double`)
   - `Alert` (Id, RunId, ReadingId, Metric, Value, Score, Severity, CreatedAt, Acknowledged)
2. Add a `ReadingDto` record for what the simulator sends.
3. Add `Limits.cs` with a normal range and an alarm limit per metric (synthetic numbers, for example vibration alarm above 3.0).
4. In the Simulator, write a `SensorModel` class: each machine has a baseline; each tick adds random noise (`Random.Shared.NextDouble()`) and a slow drift.
5. Fault injection: about every 200 ticks, multiply vibration by 3 for 5 to 10 ticks, or ramp temperature up for 30 ticks.
6. In `Worker.ExecuteAsync`, loop with a `PeriodicTimer` of 1 second and log each reading with `ILogger`.
7. Settings in `appsettings.json`: `Simulator:MachineCount = 3`, `IntervalMs = 1000`, `FaultEvery = 200`, read with the options pattern.
8. Two tests: values stay in the normal range without a fault; a fault pushes vibration over the limit.
9. `dotnet run --project src/RigPulse.Simulator` and `dotnet test`. Set a breakpoint in the loop and step through it once.

**Done when** 3 machines stream in the console, a spike shows up within about 4 minutes, tests are green, and it's committed.

### Day 3, Wed Dec 16: PostgreSQL in Docker and EF Core

Goal: the four tables exist in a local PostgreSQL with 3 machines seeded.

1. `compose.yaml` at the repo root:
   ```yaml
   services:
     db:
       image: postgres:17
       environment:
         POSTGRES_USER: rigpulse
         POSTGRES_PASSWORD: rigpulse_dev
         POSTGRES_DB: rigpulse
       ports: ["5432:5432"]
       volumes: [pgdata:/var/lib/postgresql/data]
       healthcheck:
         test: ["CMD-SHELL", "pg_isready -U rigpulse"]
         interval: 5s
         retries: 10
   volumes:
     pgdata:
   ```
2. `docker compose up -d db`, then `docker compose ps` until healthy.
3. `dotnet add src/RigPulse.Data package Npgsql.EntityFrameworkCore.PostgreSQL` and `dotnet add src/RigPulse.Api package Microsoft.EntityFrameworkCore.Design`.
4. In `RigPulse.Data`, write `RigPulseDbContext` with a DbSet per model. In `OnModelCreating`: index on Reading (RunId, Timestamp), unique index on Alert (ReadingId, Metric), seed 3 Equipment rows with `HasData`.
5. `src/RigPulse.Api/appsettings.Development.json`: `ConnectionStrings:Db = Host=localhost;Port=5432;Database=rigpulse;Username=rigpulse;Password=rigpulse_dev` (local dev only).
6. `Program.cs`: `builder.Services.AddDbContext<RigPulseDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));`
7. Migration:
   ```bash
   dotnet ef migrations add Initial -p src/RigPulse.Data -s src/RigPulse.Api
   dotnet ef database update -p src/RigPulse.Data -s src/RigPulse.Api
   ```
8. `docker compose exec db psql -U rigpulse -c "\dt"`, then connect with the PostgreSQL extension in VS Code (localhost, 5432) and look at Equipment.

**Done when** the four tables exist, Equipment has 3 rows, and the migration is committed.

### Day 4, Thu Dec 17: API endpoints, KPIs and tests

Goal: the simulator writes through the API and KPIs come back from it.

1. `dotnet add src/RigPulse.Api package Scalar.AspNetCore`, then `app.MapScalarApiReference();` next to `app.MapOpenApi();`.
2. `Endpoints` folder with one static class per area (`EquipmentEndpoints`, `RunEndpoints`, `ReadingEndpoints`, `AlertEndpoints`), each with a `Map...` extension method using `MapGroup("/api/...")`.
3. Endpoints: `POST /api/runs`, `POST /api/runs/{id}/end`, `POST /api/readings` (batch), `GET /api/equipment` (with latest reading), `GET /api/runs?equipmentId=`, `GET /api/runs/{id}/readings?from=&to=`, `GET /api/runs/{id}/kpis`.
4. `KpiCalculator` in Core as a pure function: average and max per metric, seconds above the alarm limit, count.
5. Simulator: typed client `builder.Services.AddHttpClient<RigPulseApiClient>()` with base URL from `Api:BaseUrl`. On start, create one run per machine; buffer readings and POST every 5 seconds.
6. Four tests for `KpiCalculator`: average, max, time above limit, empty list.
7. Run API and simulator in two terminals; open `/scalar` and call `/kpis` a few times.

**Done when** `/kpis` numbers change while the simulator runs, tests are green, and it's committed.

### Day 5, Fri Dec 18: everything in Docker Compose (v0.1)

Goal: one command starts the database, the API and the simulator.

1. `src/RigPulse.Api/Dockerfile`:
   ```dockerfile
   FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
   WORKDIR /src
   COPY . .
   RUN dotnet publish src/RigPulse.Api -c Release -o /app
   FROM mcr.microsoft.com/dotnet/aspnet:10.0
   WORKDIR /app
   COPY --from=build /app .
   USER $APP_UID
   EXPOSE 8080
   ENTRYPOINT ["dotnet", "RigPulse.Api.dll"]
   ```
2. Same for Simulator and Analyzer with `mcr.microsoft.com/dotnet/runtime:10.0` as the final stage.
3. `.dockerignore`: `bin/`, `obj/`, `.git/`, `node_modules/`.
4. API applies migrations at startup when `Database:MigrateOnStartup` is true (`db.Database.Migrate()` inside a scope).
5. Add `api` and `simulator` to `compose.yaml`: build context `.` with the Dockerfile path, API port `8080:8080`, `ConnectionStrings__Db: Host=db;...`, `Database__MigrateOnStartup: "true"`, `depends_on` db with `condition: service_healthy`, and `Api__BaseUrl: http://api:8080` for the simulator.
6. `docker compose down -v`, then `docker compose up --build`.
7. `git tag v0.1 && git push --tags`.

**Done when** one command starts everything and http://localhost:8080/scalar shows KPIs rising.

---

## Week 2: Dec 21 to 23

### Day 6, Mon Dec 21: ML.NET anomaly analyzer and alerts

Goal: injected faults turn into Alert rows by themselves.

1. `dotnet add src/RigPulse.Analyzer package Microsoft.ML` and `... package Microsoft.ML.TimeSeries`.
2. `SpikeDetector` class: load one metric into an `IDataView`, apply `mlContext.Transforms.DetectIidSpike(outputColumnName: "Prediction", inputColumnName: "Value", confidence: 95, pvalueHistoryLength: 30)`.
3. Read the output column (array: alert flag, score, p-value). Where the flag is 1, return reading id, value and score.
4. Analyzer worker: for each active run, load the last 300 readings by time, detect on Vibration and Temperature, insert Alert rows. The unique index stops duplicates (catch the unique violation and skip).
5. Severity = Critical when above the alarm limit, otherwise Warning.
6. Two modes: loop every 60 seconds (local), and `--once` (one pass, then exit; for the cloud job).
7. API: `GET /api/alerts?from=&severity=&equipmentId=` and `POST /api/alerts/{id}/ack`.
8. Add the `analyzer` service to `compose.yaml`.
9. Test: a flat series with a spike at position 150 is flagged near 150.

**Done when** about 5 minutes after `docker compose up`, `/api/alerts` lists alerts matching the injected faults.

### Day 7, Tue Dec 22: live feed and dashboard shell

Goal: a dashboard frame that shows the 3 machines updating live.

1. API: `TelemetryHub` class and `app.MapHub<TelemetryHub>("/hubs/telemetry")`.
2. After saving a readings batch, inject `IHubContext<TelemetryHub>` and `Clients.All.SendAsync("readings", batch)`.
3. Background service in the API that checks for new alerts every 5 seconds and sends them as `"alerts"`.
4. `npm create vite@latest web -- --template react-ts`, then `cd web && npm install`.
5. Tailwind: `npm install tailwindcss @tailwindcss/vite`, plugin in `vite.config.ts`, `@import "tailwindcss";` at the top of `src/index.css`.
6. shadcn/ui: follow its Vite installation guide (adds the `@` alias), then `npx shadcn@latest init` and `npx shadcn@latest add card badge button table tabs sidebar sonner chart skeleton`.
7. `npm install @tanstack/react-query @microsoft/signalr react-router react-markdown`.
8. `vite.config.ts`: proxy `/api` and `/hubs` to `http://localhost:8080` (`ws: true` for `/hubs`).
9. Layout: sidebar (Overview, Equipment, Alerts, Ask AI), top bar with a live-connection dot, dark mode by default.
10. `useTelemetry` hook: opens the SignalR connection, keeps the last 300 points per machine.

**Done when** `npm run dev` shows the shell with 3 machine cards whose numbers change every few seconds.

### Day 8, Wed Dec 23: dashboard pages and charts

Goal: a dashboard that looks and feels like a product.

1. Overview: 4 KPI tiles (machines online, alerts in 24 h, highest vibration now, average temperature), a live line chart of the last 5 minutes, an alert feed with Warning/Critical badges.
2. Toast (sonner) when a Critical alert arrives.
3. Equipment detail (`/equipment/:id`): run selector, one small chart per metric with the alarm limit as a reference line and alerts as dots, KPI table under it.
4. Alerts page: table with filters (severity, machine, time) and an Acknowledge button (`POST /api/alerts/{id}/ack`).
5. Loading skeletons, empty states ("No alerts in this period"), error toast when the API is down.
6. One accent color for normal, amber for Warning, red for Critical, everywhere.
7. Two screenshots for the README.

**Done when** all three pages work with live data and the screenshots are saved.

---

## Week 3: Dec 28 to 30

### Day 9, Mon Dec 28: AI assistant with function calling

Goal: a plain-English question gets an answer built from real numbers in the database.

1. `dotnet add src/RigPulse.Api package Microsoft.Extensions.AI` and `... package OllamaSharp`.
2. Settings: `AI:Provider = Ollama`, `AI:Ollama:Endpoint = http://localhost:11434`, `AI:Ollama:Model = llama3.2`. In Compose: `http://host.docker.internal:11434`.
3. `Program.cs`:
   ```csharp
   builder.Services
       .AddChatClient(new OllamaApiClient(new Uri(endpoint), model))
       .UseFunctionInvocation()
       .UseLogging();
   ```
4. `RigPulseTools` with 4 methods, each with `[Description]` on the method and parameters: `GetFleetStatus()`, `GetRunKpis(Guid runId)`, `GetAlerts(DateTimeOffset from, DateTimeOffset to, string? severity)`, `CompareRuns(Guid runA, Guid runB)`.
5. `AIFunctionFactory.Create(tools.GetRunKpis)` etc., passed in `ChatOptions.Tools`.
6. `POST /api/ask`: system prompt (answer only from tool results, say when data is missing, all data is synthetic), the question, `GetResponseAsync`. Return the answer plus the tools called (from `FunctionCallContent` in the response messages).
7. `GET /api/runs/{id}/report`: 5-line technician summary from that run's KPIs and alerts.
8. Guardrails: reject questions over 500 characters, 60-second timeout, rate limiter on `/api/ask` (`AddRateLimiter`, fixed window 10 per minute).

**Done when** "Which machine had the most vibration alerts today?" gets a correct answer and the response lists `GetAlerts`.

### Day 10, Tue Dec 29: AI in the dashboard, full local stack (v0.2)

Goal: one command runs the whole product on the Mac. This is the safe point: never cut it.

1. Ask AI page: chat panel, 4 suggested-question chips, answers rendered with `react-markdown`, "Tools used" badges under each answer.
2. "Generate report" button on the equipment detail page (`/api/runs/{id}/report`).
3. `web/Dockerfile`: `node:22-alpine` stage runs `npm ci && npm run build`, then `nginx:alpine` serves `dist`.
4. `web/nginx/default.conf.template`: serve the app with fallback to `index.html`; proxy `/api` and `/hubs` (WebSocket upgrade headers) to `${API_URL}`.
5. Add `web` to `compose.yaml`: port `3000:80`, `API_URL: http://api:8080`.
6. `docker compose down -v`, `docker compose up --build`, open http://localhost:3000.
7. `git tag v0.2 && git push --tags`.

**Done when** from zero, one command brings up db, api, simulator, analyzer and web, and every page and Ask AI work.

### Day 11, Wed Dec 30: Terraform, base Azure infrastructure

Goal: resource group, monitoring, Container Apps environment and PostgreSQL, all from code.

1. `az provider register --namespace Microsoft.App`, same for `Microsoft.DBforPostgreSQL` and `Microsoft.OperationalInsights`.
2. `infra/`: `providers.tf` (azurerm `~> 4.0`, `features {}`, `subscription_id = var.subscription_id`, plus `random`), `variables.tf` (subscription_id, location = allowed region, prefix = `rigpulse`), `main.tf`.
3. `main.tf`: `azurerm_resource_group`, `azurerm_log_analytics_workspace` (30 days), `azurerm_application_insights` (workspace-based, `daily_data_cap_in_gb = 0.1`), `azurerm_container_app_environment`.
4. Database: `random_password`, `azurerm_postgresql_flexible_server` (`sku_name = "B_Standard_B1ms"`, `storage_mb = 32768`, `version = "17"` or newest offered, public access), `azurerm_postgresql_flexible_server_database` `rigpulse`, firewall rules `0.0.0.0`–`0.0.0.0` and your own IP.
5. `outputs.tf`: server host name; password output `sensitive = true`.
6. `.gitignore`: `.terraform/`, `*.tfstate*`, `tfplan`, `*.auto.tfvars`.
7. Run (read the plan before applying):
   ```bash
   cd infra
   terraform init
   terraform fmt && terraform validate
   terraform plan -out tfplan
   terraform apply tfplan
   ```
8. Tables in the cloud DB: `dotnet ef database update -p src/RigPulse.Data -s src/RigPulse.Api --connection "Host=<host>;Database=rigpulse;Username=<admin>;Password=<password>;Ssl Mode=Require"`.
9. Portal: Cost Management > Budgets → $5 budget with email alert.
10. If unused until Jan 4: `az postgres flexible-server stop -g <rg> -n <server>`.

**Done when** `terraform apply` finishes, the server shows Ready, and the tables exist in the cloud DB.

---

## Week 4: Jan 4 to 7

### Day 12, Mon Jan 4: Container Apps and jobs with Terraform

Goal: the dashboard runs on Azure with a public URL.

1. If stopped: `az postgres flexible-server start -g <rg> -n <server>`.
2. `gh auth refresh -s write:packages`, then `gh auth token | docker login ghcr.io -u <your-github-user> --password-stdin`.
3. Build and push each image (api, simulator, analyzer, web):
   ```bash
   docker buildx build --platform linux/amd64 \
     -f src/RigPulse.Api/Dockerfile \
     -t ghcr.io/<your-github-user>/rigpulse-api:v0.2 --push .
   ```
4. On GitHub, set each package's visibility to public.
5. Terraform: user-assigned managed identity; `azurerm_container_app` `api` (external ingress 8080, `min_replicas = 0`, `max_replicas = 1`, 0.25 CPU, 0.5 Gi, connection string as a Container Apps secret referenced by `ConnectionStrings__Db`, `APPLICATIONINSIGHTS_CONNECTION_STRING`).
6. `azurerm_container_app` `web`: external ingress 80, `min_replicas = 0`, `API_URL` = API URL.
7. `azurerm_container_app_job` analyzer: schedule `*/10 * * * *`, argument `--once`.
8. `azurerm_container_app_job` simulator: manual trigger, replica timeout 1800 s (run only during demos).
9. Cloud `AI:Provider = None` for now; Ask AI shows "AI runs in local mode".
10. `terraform plan -out tfplan`, read, `terraform apply tfplan`, then `az containerapp job start -n <simulator-job> -g <rg>`.

**Done when** the web app's Azure URL opens the dashboard and live data appears after starting the simulator job.

### Day 13, Tue Jan 5: GitHub Actions CI/CD with OIDC

Goal: every push to main tests, builds and deploys, with no secrets in GitHub.

1. Identity:
   ```bash
   az ad app create --display-name rigpulse-github
   az ad sp create --id <appId>
   az role assignment create --assignee <appId> --role Contributor \
     --scope /subscriptions/<subId>/resourceGroups/<rg>
   az ad app federated-credential create --id <appId> --parameters \
     '{"name":"main","issuer":"https://token.actions.githubusercontent.com","subject":"repo:<your-github-user>/rigpulse:ref:refs/heads/main","audiences":["api://AzureADTokenExchange"]}'
   ```
2. If `az ad app create` is refused (school accounts may block it), skip OIDC and deploy with a `deploy.sh` from the Mac; note it in the README.
3. `gh variable set AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`.
4. `.github/workflows/ci.yml` (PRs and pushes): `actions/setup-dotnet` `10.0.x`, `dotnet build`, `dotnet test`; `actions/setup-node`, `npm ci`, `npm run lint`, `npm run build` in `web`.
5. `.github/workflows/deploy.yml` (push to main): `permissions: id-token: write, packages: write, contents: read`; `docker/login-action` to GHCR with `GITHUB_TOKEN`; `docker/build-push-action` for the 4 images tagged `${{ github.sha }}`.
6. Same workflow: `azure/login@v2` with the three variables, then `az containerapp update -n <app> -g <rg> --image ghcr.io/...:${{ github.sha }}` for api and web, `az containerapp job update` for the two jobs.
7. Deploy status badge in the README.

**Done when** a small commit to main turns the run green and `az containerapp show -n <api> -g <rg> --query properties.template.containers[0].image` shows the new tag.

### Day 14, Wed Jan 6: observability, Azure OpenAI, hardening

Goal: the cloud version is traceable, safe to show and, if allowed, uses Azure OpenAI.

1. `Azure.Monitor.OpenTelemetry.AspNetCore`; `builder.Services.AddOpenTelemetry().UseAzureMonitor();`.
2. `.UseOpenTelemetry()` on the chat client builder.
3. Health checks: `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, `AddHealthChecks().AddDbContextCheck<RigPulseDbContext>()`, `app.MapHealthChecks("/health")`, liveness probe on `/health` in Terraform.
4. `builder.Services.AddValidation();` with data annotations on request records; `AddProblemDetails()` and `UseExceptionHandler()`.
5. Azure OpenAI: `az cognitiveservices account create -n <name> -g <rg> -l <region> --kind OpenAI --sku S0 --custom-domain <name>`, `az cognitiveservices account list-models -n <name> -g <rg>`, deploy the smallest chat model.
6. If it works: Cognitive Services OpenAI User role for the managed identity; `Azure.AI.OpenAI`, `Microsoft.Extensions.AI.OpenAI`, `Azure.Identity`; when `AI:Provider = AzureOpenAI`: `new AzureOpenAIClient(endpoint, new DefaultAzureCredential(...)).GetChatClient(deployment).AsIChatClient()`. If blocked, keep `None` (on the cut list).
7. Check the $5 budget and the 0.1 GB daily cap.

**Done when** Application Insights > Transaction search shows one `/api/ask` with child spans, and cloud `/health` returns Healthy.

### Day 15, Thu Jan 7: README, demo and v1.0 (short day)

Goal: a repo a recruiter understands in 2 minutes. About 3.5 hours; flight at 01:30.

1. README: what it does, architecture, "run it in one command", design decisions (function calling instead of AI-written SQL, managed identity, scale to zero, ML.NET for spikes), cost, screenshots, what I'd do next.
2. Architecture as a Mermaid diagram in the README.
3. 3-minute demo with QuickTime (File > New Screen Recording), linked from the README:
   1. Architecture diagram (20 s)
   2. `docker compose up`, simulator streaming (30 s)
   3. KPIs and an alert from an injected spike (40 s)
   4. Ask: "Which run had the worst vibration today and what should a technician check first?" and show the tools called (60 s)
   5. Same system live on Azure, one trace in Application Insights (30 s)
4. `git tag v1.0 && git push --tags`, `gh release create v1.0 --generate-notes`.
5. Pin the repo on the GitHub profile.
6. `az postgres flexible-server stop -g <rg> -n <server>`; or `terraform destroy` if no demo soon.

**Done when** the v1.0 release exists, the README shows the diagram, badge and video link, and the database is stopped.

---

## If you fall behind

When a day runs more than half a day late, cut from the top and keep going. Jan 9 and 10 absorb the rest.

1. Azure OpenAI in the cloud → keep AI local with Ollama and show it in the demo video.
2. OpenTelemetry spans → plain logs in Application Insights.
3. `CompareRuns` and the run report → `/api/ask` with 3 tools.
4. Container Apps in Terraform → `az containerapp create` in a script; Terraform keeps the base infrastructure.
5. OIDC → deploy from the Mac with a script.

The Day 10 local stack is never cut.

After Jan 11, on weekends: passwordless PostgreSQL with Microsoft Entra and the managed identity, Entra sign-in on the dashboard, Key Vault, a Power BI report on the PostgreSQL data, an MCP server exposing the same tools to any AI client.
