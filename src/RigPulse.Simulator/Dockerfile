# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/RigPulse.Simulator -c Release -o /app

# ---------- Stage 2: run ----------
# "runtime" = only what is needed to run a .NET app (not a web server)
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "RigPulse.Simulator.dll"]