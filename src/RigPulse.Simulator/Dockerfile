# ============================================================
# STAGE 1: BUILD THE SENSOR SIMULATOR
# ============================================================
#
# The simulator generates readings with SensorModel in RigPulse.Core.
# RigPulseApiClient posts those readings to the API, which handles persistence.

# Docker starts from the .NET 10 SDK because this stage needs dotnet publish.
# BUILDPLATFORM selects the builder's operating system and processor architecture.
# AS build lets the second stage refer back to the published files by name.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Use /src as the current directory inside this build stage.
WORKDIR /src

# Source dot = the repository root selected by build.context in compose.yaml.
# Destination dot = /src in this stage. The root .dockerignore excludes paths such as infra/.
# Copying the shared project allows the simulator's ProjectReference to resolve.
COPY . .

# Select the simulator project, compile with the Release configuration and
# place the deployable files in /app. The program starts later at runtime.
RUN dotnet publish src/RigPulse.Simulator -c Release -o /app

# ============================================================
# STAGE 2: RUN THE SIMULATOR AS A BACKGROUND PROCESS
# ============================================================

# Start a clean runtime stage. The simulator makes outgoing HTTP requests,
# so this image needs no web server, ingress configuration or EXPOSE instruction.
FROM mcr.microsoft.com/dotnet/runtime:10.0

# Docker resolves the final DLL path relative to this directory.
WORKDIR /app

# The first /app belongs to the build stage. The final dot means this stage's /app.
# Copy the compiled program and dependencies without copying the SDK.
COPY --from=build /app .

# APP_UID is the numeric ID of the non-root user supplied by the .NET image.
USER $APP_UID

# The JSON array runs dotnet directly with the simulator DLL as its argument.
# At startup, Program.cs reads Api__BaseUrl into ApiOptions.BaseUrl.
# Worker.cs opens one run per simulated machine and sends readings in batches.
#
# Compose supplies http://api:8080 through its private service network.
# Azure jobs.tf supplies the API's HTTPS address and limits each replica to 30 minutes.
ENTRYPOINT ["dotnet", "RigPulse.Simulator.dll"]
