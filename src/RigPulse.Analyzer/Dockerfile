# BUILDPLATFORM = the chip of the computer that builds (your Mac).
# The compiler runs at full speed here; only the final image is for Azure's chip.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/RigPulse.Analyzer -c Release -o /app

# Stage 2: run with the small runtime (not a web app, so "runtime" and not "aspnet")
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "RigPulse.Analyzer.dll"]