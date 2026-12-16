# Bouwt de React-frontend en serveert hem met nginx
# Stap 1: de site bouwen
FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

# Stap 2: nginx serveert de site en stuurt /api door naar de backend
FROM nginxinc/nginx-unprivileged:stable-alpine
ENV API_URL=http://api:8080
COPY --chmod=755 nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8080
