# ============================================================
# STAGE 1: TYPE-CHECK AND BUILD THE REACT DASHBOARD
# ============================================================
#
# compose.yaml sets this service's build context to ./web.
# Every COPY source path below starts inside web/ unless --from selects another stage.

# The Node image contains npm and the JavaScript runtime used by the build tools.
# BUILDPLATFORM runs those tools on the builder's architecture.
# The resulting HTML, CSS and JavaScript run in the user's browser.
FROM --platform=$BUILDPLATFORM node:26-alpine AS build

# Docker creates /app in this stage and makes it the current directory.
WORKDIR /app

# package.json declares dependencies and scripts. package-lock.json records versions.
# Copy these two files first so changing a .tsx component alone allows Docker to
# reuse the cached dependency installation when the earlier build inputs are unchanged.
COPY package.json package-lock.json ./

# Install the locked dependency tree. npm ci fails if the manifest and lock disagree.
# Build tools such as TypeScript and Vite are needed in this stage.
RUN npm ci

# Copy the rest of the web context into /app.
# web/.dockerignore excludes local node_modules and dist so they cannot replace
# the dependencies installed above or supply an old build.
COPY . .

# package.json defines build as "tsc -b && vite build".
# tsc checks the TypeScript projects. && runs Vite only if that check succeeds.
# Vite bundles the application and writes index.html and its assets to /app/dist.
RUN npm run build

# ============================================================
# STAGE 2: SERVE THE BUILT FILES AND FORWARD BACKEND REQUESTS
# ============================================================

# This separate image runs nginx as an unprivileged user.
# Node, npm and the React source files remain in the build stage.
FROM nginxinc/nginx-unprivileged:alpine

# At startup the nginx image substitutes environment variables in its templates.
# compose.yaml supplies API_URL=http://api:8080. Azure supplies an HTTPS hostname.
# The same compiled front end can therefore use a different backend at runtime.
#
# The template has three important paths:
#   /       Serve a file or return index.html so React Router can handle the URL.
#   /api/   Forward ordinary HTTP requests to the C# API.
#   /hubs/  Forward SignalR traffic and allow a WebSocket upgrade.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template

# --from=build copies Vite's output into the directory served by nginx.
# Example: /app/dist/index.html becomes /usr/share/nginx/html/index.html.
COPY --from=build /app/dist /usr/share/nginx/html

# The template listens on 8080. Compose maps host port 3000 to that container port.
# EXPOSE documents the port. The base image already supplies nginx's startup command.
EXPOSE 8080
