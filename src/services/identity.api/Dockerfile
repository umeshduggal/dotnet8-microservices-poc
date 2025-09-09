# build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# copy csproj first for restore caching
COPY src/building-blocks/Contracts/Contracts.csproj src/building-blocks/Contracts/
COPY src/services/identity.api/identity.api.csproj src/services/identity.api/
RUN dotnet restore src/services/identity.api/identity.api.csproj
# copy all and publish
COPY . .
RUN dotnet publish src/services/identity.api/identity.api.csproj -c Release -o /app/publish

# runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet","identity.api.dll"]
