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
COPY ["services/EventService/EventService.API/EventService.API.csproj", "services/EventService/EventService.API/"]
COPY ["services/EventService/EventService.Application/EventService.Application.csproj", "services/EventService/EventService.Application/"]
COPY ["services/EventService/EventService.Infrastructure/EventService.Infrastructure.csproj", "services/EventService/EventService.Infrastructure/"]
COPY ["services/EventService/EventService.Domain/EventService.Domain.csproj", "services/EventService/EventService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/Data.Postgre/Data.Postgre.csproj", "building-blocks/Data.Postgre/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]
COPY ["services/NotificationService/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "services/NotificationService/NotificationService.Infrastructure/"]
COPY ["services/NotificationService/NotificationService.Application/NotificationService.Application.csproj", "services/NotificationService/NotificationService.Application/"]
COPY ["services/NotificationService/NotificationService.Domain/NotificationService.Domain.csproj", "services/NotificationService/NotificationService.Domain/"]

# Restore dependencies
RUN dotnet restore "services/EventService/EventService.API/EventService.API.csproj"

# Copy only necessary source files
COPY ["services/EventService/", "services/EventService/"]
COPY ["services/IdentityService/", "services/IdentityService/"]
COPY ["services/NotificationService/", "services/NotificationService/"]
COPY ["building-blocks/", "building-blocks/"]

# Build the project
WORKDIR "/src/services/EventService/EventService.API"
RUN dotnet build "EventService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "EventService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "EventService.API.dll"]