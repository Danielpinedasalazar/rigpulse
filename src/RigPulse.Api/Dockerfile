# BUILDPLATFORM = the chip of the computer that builds (your Mac).
# The compiler runs at full speed here; only the final image is for Azure's chip.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# work inside the folder /src in the box (it is created if missing)
WORKDIR /src

# copy everything from the repo (the "." on the left) into /src in the box (the "." on the right)
COPY . .

# compile the API in Release mode (faster, no debug info) and put the result in /app
RUN dotnet publish src/RigPulse.Api -c Release -o /app

# ---------- Stage 2: run (the shop window) ----------
# a new, smaller box: only the ASP.NET runtime, no compiler
FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

# take ONLY the finished result from the first stage
COPY --from=build /app .

# do not run as the all-powerful root user. $APP_UID is a normal user already inside this image
USER $APP_UID

# note: "the app listens on port 8080" (this image uses 8080 by default)
EXPOSE 8080

# the command that starts when the container starts
ENTRYPOINT ["dotnet", "RigPulse.Api.dll"]