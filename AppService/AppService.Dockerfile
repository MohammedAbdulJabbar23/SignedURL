FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5257

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY aau-test.sln ./
COPY AppService/AppService.csproj AppService/
COPY StorageService/StorageService.csproj StorageService/
COPY Protos/ Protos/

RUN dotnet restore AppService/AppService.csproj

COPY . .

WORKDIR /src/AppService
RUN dotnet build AppService.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish AppService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5257

ENTRYPOINT ["dotnet", "AppService.dll"]