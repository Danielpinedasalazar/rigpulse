# ============================================================
# STAGE 1: PUBLISH THE C# ANALYZER AND ITS DEPENDENCIES
# ============================================================
#
# This worker reads measurements from PostgreSQL, runs ML.NET spike detection
# and stores new Alert rows. It can run independently of the HTTP server.

# BuildKit supplies BUILDPLATFORM, the platform on which the build tools run.
# The SDK includes the .NET compiler. AS build gives this stage a reusable name.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Inside the build stage, relative paths below start at /src.
WORKDIR /src

# Compose passes the repository root as the build context.
# Copy its files into /src after applying the root .dockerignore rules.
# The analyzer project references both RigPulse.Core and RigPulse.Data.
COPY . .

# During the image build, compile the analyzer in Release mode.
# -o /app gathers RigPulse.Analyzer.dll, its dependencies and settings in one directory.
# This command prepares the program. No measurements are analyzed during the build.
RUN dotnet publish src/RigPulse.Analyzer -c Release -o /app

# ============================================================
# STAGE 2: START THE ANALYSIS WORKER
# ============================================================

# FROM starts the final image with the .NET runtime.
# The analyzer runs a BackgroundService and needs no ASP.NET HTTP listener.
FROM mcr.microsoft.com/dotnet/runtime:10.0

# Set the runtime working directory. This is separate from /app in the build stage.
WORKDIR /app

# Read /app from the named build stage and copy its contents to the current directory.
COPY --from=build /app .

# Use the non-root account identified by the base image's APP_UID variable.
USER $APP_UID

# ENTRYPOINT supplies the default process. The runtime supplies the database setting
# through ConnectionStrings__Db when this container starts.
#
# Local Compose: dotnet RigPulse.Analyzer.dll
#   Worker.cs runs one pass immediately, then waits for the configured timer.
#
# Azure jobs.tf: dotnet RigPulse.Analyzer.dll --once
#   Azure appends the argument. Program.cs enables one-pass mode and Worker exits
#   after the pass. Azure's schedule determines the next execution.
ENTRYPOINT ["dotnet", "RigPulse.Analyzer.dll"]
