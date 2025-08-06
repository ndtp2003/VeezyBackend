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
COPY ["services/NotificationService/NotificationService.API/NotificationService.API.csproj", "services/NotificationService/NotificationService.API/"]
COPY ["services/NotificationService/NotificationService.Application/NotificationService.Application.csproj", "services/NotificationService/NotificationService.Application/"]
COPY ["services/NotificationService/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "services/NotificationService/NotificationService.Infrastructure/"]
COPY ["services/NotificationService/NotificationService.Domain/NotificationService.Domain.csproj", "services/NotificationService/NotificationService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["Gateway/Gateway.csproj", "Gateway/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]
COPY ["building-blocks/Data.Postgre/Data.Postgre.csproj", "building-blocks/Data.Postgre/"]

# Restore dependencies
RUN dotnet restore "services/NotificationService/NotificationService.API/NotificationService.API.csproj"

# Copy only necessary source files (include Gateway but avoid appsettings.json conflict)
COPY ["services/NotificationService/", "services/NotificationService/"]
COPY ["services/IdentityService/", "services/IdentityService/"]
COPY ["building-blocks/", "building-blocks/"]
COPY ["Gateway/", "Gateway/"]
# Remove conflicting appsettings.json after copy
RUN rm -f /src/Gateway/appsettings.json /src/Gateway/appsettings.*.json || true

# Build the project
WORKDIR "/src/services/NotificationService/NotificationService.API"
RUN dotnet build "NotificationService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "NotificationService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "NotificationService.API.dll"]