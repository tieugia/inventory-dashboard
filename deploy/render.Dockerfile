# One container for hosts that run a single service (Render): the API also serves the built dashboard.
# docker build -f deploy/render.Dockerfile -t inventory-dashboard .
FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS api
WORKDIR /src
COPY . .
RUN dotnet publish src/Inventory.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=api /app .
COPY --from=web /web/dist ./wwwroot
ENV ConnectionStrings__Inventory="Data Source=/data/inventory.db" \
    ASPNETCORE_URLS=http://+:8080
RUN mkdir -p /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "Inventory.Api.dll"]
