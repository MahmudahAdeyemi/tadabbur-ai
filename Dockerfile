# Builds and runs the Tadabbur AI API (used by Render).
# The React app in /web is deployed separately (Vercel).

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore first, so package downloads are cached between builds.
COPY global.json ./
COPY Domain/Domain.csproj Domain/
COPY Application/Application.csproj Application/
COPY Infrastructure/Infrastructure.csproj Infrastructure/
COPY api/api.csproj api/
RUN dotnet restore api/api.csproj

COPY Domain/ Domain/
COPY Application/ Application/
COPY Infrastructure/ Infrastructure/
COPY api/ api/
RUN dotnet publish api/api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

# Render sends traffic to port 10000 by default.
ENV ASPNETCORE_URLS=http://+:10000 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000

# Run as the non-root user that comes with the image.
USER $APP_UID
ENTRYPOINT ["dotnet", "api.dll"]
