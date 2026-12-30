# ============================================================
# STAGE 1: COMPILE AND PUBLISH THE ASP.NET CORE API
# ============================================================
#
# compose.yaml sets the build context to the repository root.
# This lets the compiler resolve the API's references to RigPulse.Core and RigPulse.Data.
# Docker reads COPY source paths from that context, even though this file is under src/.

# FROM starts a build stage. The .NET SDK contains the compiler and publish tools.
# BUILDPLATFORM is supplied by BuildKit, for example linux/arm64 on an ARM Linux builder.
# AS build names this stage so the next stage can retrieve its output.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Set the working directory for later RUN commands and relative destinations.
# Docker creates /src inside this stage if it does not already exist.
WORKDIR /src

# First dot = files from the build context, filtered by the root .dockerignore.
# Second dot = the current directory inside this stage, which is /src.
# Example: src/RigPulse.Api/Program.cs becomes /src/src/RigPulse.Api/Program.cs.
COPY . .

# dotnet publish restores dependencies, builds the project and prepares deployable files.
# src/RigPulse.Api selects the project relative to WORKDIR.
# -c Release selects the Release build configuration.
# -o /app writes the DLL, dependency information and configuration to /app.
RUN dotnet publish src/RigPulse.Api -c Release -o /app

# ============================================================
# STAGE 2: RUN THE PUBLISHED API
# ============================================================

# A new FROM starts a separate filesystem. The ASP.NET runtime hosts HTTP and SignalR.
# This final stage uses the requested target platform by default.
# The publish command above does not explicitly choose a target runtime identifier.
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# This /app belongs to the runtime stage. The previous stage has its own /app.
WORKDIR /app

# --from=build selects the first stage as the source.
# Copy its published output into the runtime working directory.
# The SDK and the source tree under /src stay in the build stage.
COPY --from=build /app .

# APP_UID comes from the .NET base image. Run the process with that non-root user ID.
USER $APP_UID

# EXPOSE documents the expected container port. Compose publishes it as 8080:8080.
# In Azure, apps.tf routes incoming requests to target_port = 8080.
EXPOSE 8080

# The JSON array is the executable followed by its arguments.
# At container startup, dotnet loads /app/RigPulse.Api.dll and executes Program.cs.
# That program registers the endpoints, the SignalR hub and the alert publisher.
ENTRYPOINT ["dotnet", "RigPulse.Api.dll"]
