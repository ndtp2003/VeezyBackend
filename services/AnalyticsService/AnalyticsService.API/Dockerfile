# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy solution file
COPY ["VeezyBackend.sln", "."]

# Copy project files
COPY ["services/AnalyticsService/AnalyticsService.API/AnalyticsService.API.csproj", "services/AnalyticsService/AnalyticsService.API/"]
COPY ["services/AnalyticsService/AnalyticsService.Application/AnalyticsService.Application.csproj", "services/AnalyticsService/AnalyticsService.Application/"]
COPY ["services/AnalyticsService/AnalyticsService.Infrastructure/AnalyticsService.Infrastructure.csproj", "services/AnalyticsService/AnalyticsService.Infrastructure/"]
COPY ["services/AnalyticsService/AnalyticsService.Domain/AnalyticsService.Domain.csproj", "services/AnalyticsService/AnalyticsService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]

# Restore dependencies
RUN dotnet restore "services/AnalyticsService/AnalyticsService.API/AnalyticsService.API.csproj"

# Copy everything else
COPY . .

# Build the project
WORKDIR "/src/services/AnalyticsService/AnalyticsService.API"
RUN dotnet build "AnalyticsService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "AnalyticsService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "AnalyticsService.API.dll"]