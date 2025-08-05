FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/ChatService/ChatService.API/ChatService.API.csproj", "services/ChatService/ChatService.API/"]
COPY ["services/ChatService/ChatService.Application/ChatService.Application.csproj", "services/ChatService/ChatService.Application/"]
COPY ["services/ChatService/ChatService.Domain/ChatService.Domain.csproj", "services/ChatService/ChatService.Domain/"]
COPY ["services/ChatService/ChatService.Infrastructure/ChatService.Infrastructure.csproj", "services/ChatService/ChatService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
RUN dotnet restore "services/ChatService/ChatService.API/ChatService.API.csproj"
COPY . .
WORKDIR "/src/services/ChatService/ChatService.API"
RUN dotnet build "ChatService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ChatService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ChatService.API.dll"] 