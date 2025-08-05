FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/AnalyticsService/AnalyticsService.API/AnalyticsService.API.csproj", "services/AnalyticsService/AnalyticsService.API/"]
COPY ["services/AnalyticsService/AnalyticsService.Application/AnalyticsService.Application.csproj", "services/AnalyticsService/AnalyticsService.Application/"]
COPY ["services/AnalyticsService/AnalyticsService.Domain/AnalyticsService.Domain.csproj", "services/AnalyticsService/AnalyticsService.Domain/"]
COPY ["services/AnalyticsService/AnalyticsService.Infrastructure/AnalyticsService.Infrastructure.csproj", "services/AnalyticsService/AnalyticsService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
RUN dotnet restore "services/AnalyticsService/AnalyticsService.API/AnalyticsService.API.csproj"
COPY . .
WORKDIR "/src/services/AnalyticsService/AnalyticsService.API"
RUN dotnet build "AnalyticsService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AnalyticsService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AnalyticsService.API.dll"] 