FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5246

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY aau-test.sln ./
COPY AppService/AppService.csproj AppService/
COPY StorageService/StorageService.csproj StorageService/
COPY Protos/ Protos/

RUN dotnet restore StorageService/StorageService.csproj

COPY . .

WORKDIR /src/StorageService
RUN dotnet build StorageService.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish StorageService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Copy certificate
COPY StorageService/cert.pfx ./cert.pfx

# Extract certificate and trust it
RUN apt-get update && apt-get install -y openssl ca-certificates && \
    openssl pkcs12 -in cert.pfx -clcerts -nokeys -out cert.crt -passin pass:YourPasswordHere && \
    cp cert.crt /usr/local/share/ca-certificates/storageservice.crt && \
    update-ca-certificates && \
    rm cert.crt && \
    apt-get clean && \
    rm -rf /var/lib/apt/lists/*

RUN mkdir -p /app/uploads

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=https://+:5246

ENTRYPOINT ["dotnet", "StorageService.dll"]