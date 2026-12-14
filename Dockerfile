# syntax=docker/dockerfile:1
# WorldOfWarcraft consumer image. Build context: the repository root.
#   docker build --secret id=github_token,env=GITHUB_TOKEN -t gamerscommunity/worldofwarcraft-consumer .
# The token (read:packages) restores GamersCommunity.Core from GitHub Packages; as a secret it never lands in a layer.
# compose.yml passes it as the GITHUB_TOKEN build argument instead, which Podman builds accept everywhere.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG GITHUB_TOKEN=
WORKDIR /src

COPY nuget.config Directory.Build.props stylecop.json .editorconfig ./
COPY WorldOfWarcraft.Consumer/WorldOfWarcraft.Consumer.csproj WorldOfWarcraft.Consumer/
COPY WorldOfWarcraft.Database/WorldOfWarcraft.Database.csproj WorldOfWarcraft.Database/
RUN --mount=type=secret,id=github_token,env=GITHUB_TOKEN_SECRET \
    TOKEN="${GITHUB_TOKEN_SECRET:-$GITHUB_TOKEN}"; \
    if [ -n "$TOKEN" ]; then \
      dotnet nuget update source github --configfile nuget.config \
        --username x-access-token --password "$TOKEN" --store-password-in-clear-text; \
    fi \
    && dotnet restore WorldOfWarcraft.Consumer/WorldOfWarcraft.Consumer.csproj \
    && rm -f nuget.config

COPY WorldOfWarcraft.Consumer/ WorldOfWarcraft.Consumer/
COPY WorldOfWarcraft.Database/ WorldOfWarcraft.Database/
RUN dotnet publish WorldOfWarcraft.Consumer/WorldOfWarcraft.Consumer.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG VERSION=
LABEL org.opencontainers.image.title="gamerscommunity-worldofwarcraft-consumer" org.opencontainers.image.version="${VERSION}"
ENV APP_VERSION="${VERSION}" \
    DOTNET_ENVIRONMENT=Docker
WORKDIR /app
RUN chown app:app /app
COPY --from=build --chown=app:app /app/publish .
USER app
ENTRYPOINT ["dotnet", "WorldOfWarcraft.Consumer.dll"]
