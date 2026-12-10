# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first, so that this layer is cached until a project file changes
COPY WMS.Practice.APIs/WMS.Practice.APIs.csproj WMS.Practice.APIs/
COPY WMS.Practice.Application/WMS.Practice.Application.csproj WMS.Practice.Application/
COPY WMS.Practice.Infrastructure/WMS.Practice.Infrastructure.csproj WMS.Practice.Infrastructure/
COPY WMS.Practice.Domain/WMS.Practice.Domain.csproj WMS.Practice.Domain/
RUN dotnet restore WMS.Practice.APIs/WMS.Practice.APIs.csproj

COPY . .
RUN dotnet publish WMS.Practice.APIs/WMS.Practice.APIs.csproj -c Release -o /app/publish --no-restore -p:UseAppHost=false

# Runtime stage (Debian based: it includes the ICU and time zone data that the Vietnam time conversion needs)
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080

# Render passes the port to listen on in PORT; 8080 is used when it is not set
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet WMS.Practice.APIs.dll"]
