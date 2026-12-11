
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY SmartHR.API.csproj ./
RUN dotnet restore SmartHR.API.csproj

COPY . .
RUN dotnet publish SmartHR.API.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["sh", "-c", "dotnet SmartHR.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
