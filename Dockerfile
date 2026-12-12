FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["SimpleAuctions/SimpleAuctions.csproj", "SimpleAuctions/"]
RUN dotnet restore "SimpleAuctions/SimpleAuctions.csproj"

COPY SimpleAuctions/ SimpleAuctions/
RUN dotnet publish "SimpleAuctions/SimpleAuctions.csproj" -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish/ .
CMD ["sh", "-c", "export ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000}; exec dotnet SimpleAuctions.dll"]