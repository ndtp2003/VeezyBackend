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
COPY ["services/ChatService/ChatService.API/ChatService.API.csproj", "services/ChatService/ChatService.API/"]
COPY ["services/ChatService/ChatService.Application/ChatService.Application.csproj", "services/ChatService/ChatService.Application/"]
COPY ["services/ChatService/ChatService.Infrastructure/ChatService.Infrastructure.csproj", "services/ChatService/ChatService.Infrastructure/"]
COPY ["services/ChatService/ChatService.Domain/ChatService.Domain.csproj", "services/ChatService/ChatService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/Data.Postgre/Data.Postgre.csproj", "building-blocks/Data.Postgre/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]

# Restore dependencies
RUN dotnet restore "services/ChatService/ChatService.API/ChatService.API.csproj"

# Copy everything else
COPY . .

# Build the project
WORKDIR "/src/services/ChatService/ChatService.API"
RUN dotnet build "ChatService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
# Remove conflicting appsettings files before publish
RUN find /src -name "appsettings*.json" ! -path "*/ChatService.API/*" -delete || true
RUN dotnet publish "ChatService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "ChatService.API.dll"]