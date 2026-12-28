FROM node:24-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# Liegt damit wie im Projekt eine Ebene über dem Frontend.
COPY --from=openapi /app/openapi.json /openapi.json
RUN npm run build

FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist/lingo-frontend/browser /usr/share/nginx/html
EXPOSE 80
