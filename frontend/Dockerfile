# Bouwt de React-frontend en serveert hem met nginx
# De basis-images komen van AWS ECR Public in plaats van Docker Hub:
# Docker Hub weigerde builds in GitHub Actions met "429 Too Many Requests".
# Stap 1: de site bouwen
FROM public.ecr.aws/docker/library/node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

# Stap 2: nginx serveert de site en stuurt /api door naar de backend
FROM public.ecr.aws/nginx/nginx-unprivileged:stable-alpine
ENV API_URL=http://api:8080
COPY --chmod=755 nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8080
