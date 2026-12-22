FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FlagForge.sln Directory.Build.props global.json ./
COPY src/FlagForge.Domain/FlagForge.Domain.csproj src/FlagForge.Domain/
COPY src/FlagForge.Application/FlagForge.Application.csproj src/FlagForge.Application/
COPY src/FlagForge.Infrastructure/FlagForge.Infrastructure.csproj src/FlagForge.Infrastructure/
COPY src/FlagForge.Api/FlagForge.Api.csproj src/FlagForge.Api/
COPY tests/FlagForge.UnitTests/FlagForge.UnitTests.csproj tests/FlagForge.UnitTests/
COPY tests/FlagForge.IntegrationTests/FlagForge.IntegrationTests.csproj tests/FlagForge.IntegrationTests/

RUN dotnet restore FlagForge.sln

COPY . .
RUN dotnet publish src/FlagForge.Api/FlagForge.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "FlagForge.Api.dll"]
