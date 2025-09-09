# build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# copy csproj first for restore caching
COPY src/building-blocks/Contracts/Contracts.csproj src/building-blocks/Contracts/
COPY src/services/catalog.api/catalog.api.csproj src/services/catalog.api/
RUN dotnet restore src/services/catalog.api/catalog.api.csproj
# copy all and publish
COPY . .
RUN dotnet publish src/services/catalog.api/catalog.api.csproj -c Release -o /app/publish

# runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet","catalog.api.dll"]
