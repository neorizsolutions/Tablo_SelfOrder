# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files first to leverage Docker cache
COPY ["Tablo.sln", "./"]
COPY ["src/Tablo.Api/Tablo.Api.csproj", "src/Tablo.Api/"]
COPY ["src/Tablo.Application/Tablo.Application.csproj", "src/Tablo.Application/"]
COPY ["src/Tablo.Domain/Tablo.Domain.csproj", "src/Tablo.Domain/"]
COPY ["src/Tablo.Infrastructure/Tablo.Infrastructure.csproj", "src/Tablo.Infrastructure/"]
COPY ["tests/Tablo.UnitTests/Tablo.UnitTests.csproj", "tests/Tablo.UnitTests/"]
COPY ["tests/Tablo.IntegrationTests/Tablo.IntegrationTests.csproj", "tests/Tablo.IntegrationTests/"]

RUN dotnet restore "Tablo.sln"

# Copy the rest of the source code
COPY . .

# Publish the API project
WORKDIR "/src/src/Tablo.Api"
RUN dotnet publish "Tablo.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Cloud Run requirements
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Production Environment
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

# Do not run as root
USER $APP_UID

ENTRYPOINT ["dotnet", "Tablo.Api.dll"]
