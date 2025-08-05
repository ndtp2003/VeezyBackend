FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/IdentityService/IdentityService.API/IdentityService.API.csproj", "services/IdentityService/IdentityService.API/"]
COPY ["services/IdentityService/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityService/IdentityService.Application/"]
COPY ["services/IdentityService/IdentityService.Domain/IdentityService.Domain.csproj", "services/IdentityService/IdentityService.Domain/"]
COPY ["services/IdentityService/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityService/IdentityService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
COPY ["services/NotificationService/NotificationService.Application/NotificationService.Application.csproj", "services/NotificationService/NotificationService.Application/"]
COPY ["services/NotificationService/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "services/NotificationService/NotificationService.Infrastructure/"]
RUN dotnet restore "services/IdentityService/IdentityService.API/IdentityService.API.csproj"
COPY . .
WORKDIR "/src/services/IdentityService/IdentityService.API"
RUN dotnet build "IdentityService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "IdentityService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "IdentityService.API.dll"] 