# Build on your Mac's chip: the result is only HTML, CSS and JS, which work on any chip.
FROM --platform=$BUILDPLATFORM node:26-alpine AS build
WORKDIR /app
# Copy the package lists first, so Docker reuses the install when only your code changes.
COPY package.json package-lock.json ./
# ci = install exactly the versions in package-lock.json
RUN npm ci
COPY . .
RUN npm run build

# Stage 2: only nginx and the built files. "unprivileged" = it doesn't run as root.
FROM nginxinc/nginx-unprivileged:alpine
# At startup, nginx fills ${API_URL} in this template with the environment variable.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8080