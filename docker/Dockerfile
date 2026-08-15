# ---- Stage 1: Build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore dependencies (cached layer)
COPY src/DockerAspNetCore/DockerAspNetCore.csproj ./src/DockerAspNetCore/
RUN dotnet restore src/DockerAspNetCore/DockerAspNetCore.csproj

# Copy source and publish
COPY src/ ./src/
WORKDIR /src/src/DockerAspNetCore
RUN dotnet publish -c Release -o /app/publish --no-restore

# ---- Stage 2: Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Create non-root user for security
RUN addgroup --system --gid 1001 appgroup && \
    adduser --system --uid 1001 --gid 1001 appuser

COPY --from=build /app/publish ./
RUN chown -R appuser:appgroup /app

USER appuser

EXPOSE 5000

ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD curl --fail http://localhost:5000/health || exit 1

ENTRYPOINT ["dotnet", "DockerAspNetCore.dll"]