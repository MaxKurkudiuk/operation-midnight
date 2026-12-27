# Етап 7D — multi-stage збірка Angular + Nginx (канон Stage-07, крок 7.4.2)
# Контекст збірки: ./frontend/escape-room-ui (див. docker-compose.yml)

# --- Stage 1: build ---
FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build --configuration production

# --- Stage 2: runtime (Nginx: SPA + проксування /hubs/ на api:8080) ---
FROM nginx:alpine
COPY --from=build /app/dist/escape-room-ui/browser /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
