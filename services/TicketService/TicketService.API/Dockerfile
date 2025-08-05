FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/TicketService/TicketService.API/TicketService.API.csproj", "services/TicketService/TicketService.API/"]
COPY ["services/TicketService/TicketService.Application/TicketService.Application.csproj", "services/TicketService/TicketService.Application/"]
COPY ["services/TicketService/TicketService.Domain/TicketService.Domain.csproj", "services/TicketService/TicketService.Domain/"]
COPY ["services/TicketService/TicketService.Infrastructure/TicketService.Infrastructure.csproj", "services/TicketService/TicketService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
RUN dotnet restore "services/TicketService/TicketService.API/TicketService.API.csproj"
COPY . .
WORKDIR "/src/services/TicketService/TicketService.API"
RUN dotnet build "TicketService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TicketService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TicketService.API.dll"] 