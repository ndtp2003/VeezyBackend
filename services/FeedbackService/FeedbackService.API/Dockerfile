FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/FeedbackService/FeedbackService.API/FeedbackService.API.csproj", "services/FeedbackService/FeedbackService.API/"]
COPY ["services/FeedbackService/FeedbackService.Application/FeedbackService.Application.csproj", "services/FeedbackService/FeedbackService.Application/"]
COPY ["services/FeedbackService/FeedbackService.Domain/FeedbackService.Domain.csproj", "services/FeedbackService/FeedbackService.Domain/"]
COPY ["services/FeedbackService/FeedbackService.Infrastructure/FeedbackService.Infrastructure.csproj", "services/FeedbackService/FeedbackService.Infrastructure/"]
COPY ["building-blocks/SharedPref/SharedPref.csproj", "building-blocks/SharedPref/"]
COPY ["building-blocks/Data.Mongo/Data.Mongo.csproj", "building-blocks/Data.Mongo/"]
RUN dotnet restore "services/FeedbackService/FeedbackService.API/FeedbackService.API.csproj"
COPY . .
WORKDIR "/src/services/FeedbackService/FeedbackService.API"
RUN dotnet build "FeedbackService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "FeedbackService.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FeedbackService.API.dll"] 