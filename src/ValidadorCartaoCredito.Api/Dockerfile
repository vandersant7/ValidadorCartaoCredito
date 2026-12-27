# ValidaCartão — API (Minimal API .NET 10)
# Build a partir da raiz do repositório:
#   docker build -f src/ValidadorCartaoCredito.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ src/
RUN dotnet restore src/ValidadorCartaoCredito.Api/ValidadorCartaoCredito.Api.csproj \
 && dotnet publish src/ValidadorCartaoCredito.Api/ValidadorCartaoCredito.Api.csproj \
      -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# curl só para o healthcheck do compose conferir GET /health.
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ValidadorCartaoCredito.Api.dll"]
