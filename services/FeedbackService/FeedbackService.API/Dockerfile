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
COPY ["services/FeedbackService/FeedbackService.API/FeedbackService.API.csproj", "services/FeedbackService/FeedbackService.API/"]
COPY ["services/FeedbackService/FeedbackService.Application/FeedbackService.Application.csproj", "services/FeedbackService/FeedbackService.Application/"]
COPY ["services/FeedbackService/FeedbackService.Infrastructure/FeedbackService.Infrastructure.csproj", "services/FeedbackService/FeedbackService.Infrastructure/"]
COPY ["services/FeedbackService/FeedbackService.Domain/FeedbackService.Domain.csproj", "services/FeedbackService/FeedbackService.Domain/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["Gateway/Gateway.csproj", "Gateway/"]

# Restore dependencies
RUN dotnet restore "services/FeedbackService/FeedbackService.API/FeedbackService.API.csproj"

# Copy only necessary source files (include Gateway with selective copy to avoid appsettings.json conflict)
COPY ["services/FeedbackService/", "services/FeedbackService/"]
COPY ["building-blocks/", "building-blocks/"]
# Copy Gateway but exclude appsettings.json files
COPY ["Gateway/", "Gateway/"]
# Remove conflicting appsettings.json after copy
RUN rm -f /src/Gateway/appsettings.json /src/Gateway/appsettings.*.json || true

# Build the project
WORKDIR "/src/services/FeedbackService/FeedbackService.API"
RUN dotnet build "FeedbackService.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "FeedbackService.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "FeedbackService.API.dll"]