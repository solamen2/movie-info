# Learn about building .NET container images:
# https://github.com/dotnet/dotnet-docker/blob/main/samples/README.md
# The images are pinned by digest, so that a build always starts from the same, known image. Dependabot (see
# .github/dependabot.yml) proposes the new digest when Microsoft updates an image. By hand, the digest is the
# "Digest:" line of: docker buildx imagetools inspect mcr.microsoft.com/dotnet/sdk:11.0
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0@sha256:6a14ece77c00a311b43289dd63ba7ae5aec70242374648fb9c32e629a1434f7d AS build
ARG TARGETARCH
WORKDIR /source

# Install npm for publish step later (so we can build React)
# (pipefail: without it, a failed download of the setup script would go unnoticed, since only bash's result counts)
SHELL ["/bin/bash", "-o", "pipefail", "-c"]
RUN apt-get update -yq && apt-get upgrade -yq \
    && apt-get install -yq --no-install-recommends ca-certificates curl \
    && curl -fsSL https://deb.nodesource.com/setup_26.x | bash - \
    && apt-get install -yq --no-install-recommends nodejs build-essential \
    && rm -rf /var/lib/apt/lists/*

# Copy project file and restore as distinct layers
COPY --link ./MovieInfoBackend/MovieInfoBackend/*.csproj .
RUN dotnet restore -a $TARGETARCH

# Copy source code and publish app
FROM build AS publish
COPY --link MovieInfoBackend/MovieInfoBackend/. .
COPY --link movie-info-frontend movie-info-frontend
RUN dotnet publish -a $TARGETARCH --no-restore -o /app -c Release

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:11.0@sha256:ec42ae2b180bd5ac1bb71d9aa746edacde13428a75ebc4d859917742a63edc30 AS deploy
# Security updates to the operating system's packages that came out after the base image above was built
# hadolint ignore=DL3005
RUN apt-get update -yq && apt-get upgrade -yq --no-install-recommends \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_HTTP_PORT=8080
EXPOSE 8080
WORKDIR /app
COPY --link --from=publish /app .
USER $APP_UID
ENTRYPOINT ["./MovieInfoBackend"]
