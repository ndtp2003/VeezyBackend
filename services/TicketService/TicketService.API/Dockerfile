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
COPY ["services/TicketService/TicketService.API/TicketService.API.csproj", "services/TicketService/TicketService.API/"]
COPY ["services/TicketService/TicketService.Application/TicketService.Application.csproj", "services/TicketService/TicketService.Application/"]
COPY ["services/TicketService/TicketService.Infrastructure/TicketService.Infrastructure.csproj", "services/TicketService/TicketService.Infrastructure/"]
COPY ["services/TicketService/TicketService.Domain/TicketService.Domain.csproj", "services/TicketService/TicketService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/Data.Postgre/Data.Postgre.csproj", "building-blocks/Data.Postgre/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]
COPY ["services/NotificationService/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "services/NotificationService/NotificationService.Infrastructure/"]
COPY ["services/NotificationService/NotificationService.Application/NotificationService.Application.csproj", "services/NotificationService/NotificationService.Application/"]
COPY ["services/NotificationService/NotificationService.Domain/NotificationService.Domain.csproj", "services/NotificationService/NotificationService.Domain/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]

# Restore dependencies
RUN dotnet restore "services/TicketService/TicketService.API/TicketService.API.csproj"

# Copy only necessary source files (avoid Gateway appsettings.json conflict)
COPY ["services/TicketService/", "services/TicketService/"]
COPY ["services/IdentityService/", "services/IdentityService/"]
COPY ["services/NotificationService/", "services/NotificationService/"]
COPY ["building-blocks/", "building-blocks/"]

# Build the project
WORKDIR "/src/services/TicketService/TicketService.API"
RUN dotnet build "TicketService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "TicketService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "TicketService.API.dll"]