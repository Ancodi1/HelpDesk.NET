# Reviewed immutable bases; update digests deliberately with validation.
ARG NODE_IMAGE=node:24-bookworm-slim@sha256:01d566e8d94d8c619591d78652babfccd3c6992a3dffa9ed5ab39e11cf6c70e9
ARG SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0.404@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d
ARG RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0.15@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21
FROM ${NODE_IMAGE} AS web
RUN npm install --global npm@11.12.1 --no-audit --no-fund
WORKDIR /src
COPY HelpDesk.Web/package.json HelpDesk.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY HelpDesk.Web/ ./
RUN npm run build -- --configuration production

FROM ${SDK_IMAGE} AS api
WORKDIR /src
COPY Directory.Build.props ./
COPY HelpDesk.Api/HelpDesk.Api.csproj HelpDesk.Api/packages.lock.json HelpDesk.Api/
RUN dotnet restore HelpDesk.Api/HelpDesk.Api.csproj --locked-mode
COPY HelpDesk.Api/ HelpDesk.Api/
RUN dotnet publish HelpDesk.Api/HelpDesk.Api.csproj -c Release --no-restore -o /out /p:UseAppHost=false \
    && rm -f /out/appsettings.Development.json
COPY --from=web /src/dist/helpdesk-web/browser/ /out/wwwroot/

FROM ${RUNTIME_IMAGE} AS final
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_HTTP_PORTS=8080
COPY --from=api /out/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HelpDesk.Api.dll"]
