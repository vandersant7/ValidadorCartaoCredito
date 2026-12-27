# ValidaCartão — Frontend (Razor Pages .NET 10)
# Build a partir da raiz do repositório:
#   docker build -f src/ValidadorCartaoCredito.Frontend/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ src/
RUN dotnet restore src/ValidadorCartaoCredito.Frontend/ValidadorCartaoCredito.Frontend.csproj \
 && dotnet publish src/ValidadorCartaoCredito.Frontend/ValidadorCartaoCredito.Frontend.csproj \
      -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ValidadorCartaoCredito.Frontend.dll"]
