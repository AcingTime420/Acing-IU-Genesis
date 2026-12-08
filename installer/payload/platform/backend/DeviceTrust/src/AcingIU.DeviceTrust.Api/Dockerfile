FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY AcingIU.DeviceTrust.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0.34-alpine3.24@sha256:862a092806bace0c5219879fdbc42da770ac4975a35499ecadc9ede79a21d244 AS runtime

# Apply Alpine security fixes newer than the digest-pinned runtime base.
RUN apk upgrade --no-cache
WORKDIR /app
RUN wget --help >/dev/null 2>&1
ENV ASPNETCORE_URLS=http://+:8081
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
USER app
EXPOSE 8081
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
  CMD wget -qO- http://127.0.0.1:8081/health/live || exit 1
ENTRYPOINT ["dotnet", "AcingIU.DeviceTrust.Api.dll"]
