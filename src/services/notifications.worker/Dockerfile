# build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/building-blocks/Contracts/Contracts.csproj src/building-blocks/Contracts/
COPY src/services/notifications.worker/notifications.worker.csproj src/services/notifications.worker/
RUN dotnet restore src/services/notifications.worker/notifications.worker.csproj
COPY . .
RUN dotnet publish src/services/notifications.worker/notifications.worker.csproj -c Release -o /app/publish

# runtime stage
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet","notifications.worker.dll"]
