FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY WeatherDemo.sln ./
COPY src/WeatherDemo.Domain/WeatherDemo.Domain.csproj src/WeatherDemo.Domain/
COPY src/WeatherDemo.Application/WeatherDemo.Application.csproj src/WeatherDemo.Application/
COPY src/WeatherDemo.Infrastructure/WeatherDemo.Infrastructure.csproj src/WeatherDemo.Infrastructure/
COPY src/WeatherDemo.Api/WeatherDemo.Api.csproj src/WeatherDemo.Api/
COPY src/WeatherDemo.FakeWeatherApi/WeatherDemo.FakeWeatherApi.csproj src/WeatherDemo.FakeWeatherApi/
COPY tests/WeatherDemo.UnitTests/WeatherDemo.UnitTests.csproj tests/WeatherDemo.UnitTests/
COPY tests/WeatherDemo.IntegrationTests/WeatherDemo.IntegrationTests.csproj tests/WeatherDemo.IntegrationTests/

RUN dotnet restore src/WeatherDemo.Api/WeatherDemo.Api.csproj

COPY . .
RUN dotnet publish src/WeatherDemo.Api/WeatherDemo.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WeatherDemo.Api.dll"]
