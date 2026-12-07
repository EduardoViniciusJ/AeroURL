# Two stages: Node only builds the files; the final image is nginx without root, serving static files.

FROM node:24-alpine AS build
WORKDIR /src

# Dependencies first: this layer is reused while package*.json do not change.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# nginx-unprivileged runs as user 101 and listens on 8080: no root inside the container.
FROM nginxinc/nginx-unprivileged:1.29-alpine AS web
COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY nginx/security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /src/dist/aerourl-web/browser /usr/share/nginx/html
EXPOSE 8080
