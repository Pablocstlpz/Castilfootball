# Frontend de CastilFootball: build de Angular y nginx que sirve la SPA y reenvía /api a la API.
FROM node:22-alpine AS build
WORKDIR /app
RUN corepack enable
COPY package.json pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
# CONFIGURACION=demo usa environments.demo.ts (API en /api y cuentas de prueba)
ARG CONFIGURACION=demo
RUN pnpm exec ng build --configuration ${CONFIGURACION}

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/castilfootball/browser /usr/share/nginx/html
EXPOSE 80
