# syntax=docker/dockerfile:1
FROM --platform=$BUILDPLATFORM node:24-alpine AS page
WORKDIR /web
COPY src/SignalStore.Web/package.json src/SignalStore.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/SignalStore.Web .
RUN npm run build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS server
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src src
COPY --from=page /web/dist src/SignalStore.Web/dist
RUN --mount=type=cache,target=/root/.nuget/packages dotnet publish src/SignalStore.Server --configuration Release --output /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=server /app .
ENV DOTNET_ThreadPool_UnfairSemaphoreSpinLimit=0
USER $APP_UID
EXPOSE 8080 8081 11111 30000
ENTRYPOINT ["dotnet", "SignalStore.Server.dll"]
