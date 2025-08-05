FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/EventService/EventService.API/EventService.API.csproj", "services/EventService/EventService.API/"]
COPY ["services/EventService/EventService.Application/EventService.Application.csproj", "services/EventService/EventService.Application/"]
COPY ["services/EventService/EventService.Domain/EventService.Domain.csproj", "services/EventService/EventService.Domain/"]
COPY ["services/EventService/EventService.Infrastructure/EventService.Infrastructure.csproj", "services/EventService/EventService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
RUN dotnet restore "services/EventService/EventService.API/EventService.API.csproj"
COPY . .
WORKDIR "/src/services/EventService/EventService.API"
RUN dotnet build "EventService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EventService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EventService.API.dll"] 