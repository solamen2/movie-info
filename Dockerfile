# Learn about building .NET container images:
# https://github.com/dotnet/dotnet-docker/blob/main/samples/README.md
# The images are pinned by digest, so that a build always starts from the same, known image. Dependabot (see
# .github/dependabot.yml) proposes the new digest when Microsoft updates an image. By hand, the digest is the
# "Digest:" line of: docker buildx imagetools inspect mcr.microsoft.com/dotnet/sdk:11.0

# Only here to copy Node from (see below)
FROM --platform=$BUILDPLATFORM node:26-bookworm-slim@sha256:4a5807762790d6e489c993634938788d597859e636be4c5219f4f3690119ba2f AS node

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831 AS build
ARG TARGETARCH
WORKDIR /source

# Install Node and npm for publish step later (so we can build React). They are copied from the official Node image,
# which is pinned by digest above, rather than installed by a setup script downloaded during the build.
COPY --from=node /usr/local/bin/ /usr/local/bin/
COPY --from=node /usr/local/lib/node_modules/ /usr/local/lib/node_modules/
RUN apt-get update -yq && apt-get upgrade -yq \
    && apt-get install -yq --no-install-recommends build-essential \
    && rm -rf /var/lib/apt/lists/*

# The project is built in the same place, relative to the files above it, as in the repository: MSBuild looks in
# the folders above a project for Directory.Build.props (warnings as errors, the analyzers) and .editorconfig (the
# rules' settings, which name the generated migrations by their path). That way the image is built under the same
# rules as a build on a developer's machine or in CI.
COPY --link ./.editorconfig ./
COPY --link ./MovieInfoBackend/Directory.Build.props ./MovieInfoBackend/
WORKDIR /source/MovieInfoBackend/MovieInfoBackend

# Copy project file and restore as distinct layers
# "locked-mode": exactly the packages in packages.lock.json, each checked against the hash recorded there. The
# restore covers both platforms the image is built for (RuntimeIdentifiers in the project file), since the lock
# file only matches the project as a whole; the publish step below then picks the one being built.
COPY --link ./MovieInfoBackend/MovieInfoBackend/*.csproj ./MovieInfoBackend/MovieInfoBackend/packages.lock.json ./
RUN dotnet restore --locked-mode

# Copy source code and publish app
FROM build AS publish
COPY --link MovieInfoBackend/MovieInfoBackend/. .
COPY --link movie-info-frontend movie-info-frontend
RUN dotnet publish -a $TARGETARCH --no-restore -o /app -c Release

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:11.0@sha256:5cc5fe85eb117efd296c76547c44d24ff2aea1e90000a881f0a1c15748efda60 AS deploy
# Security updates to the operating system's packages that came out after the base image above was built
# hadolint ignore=DL3005
RUN apt-get update -yq && apt-get upgrade -yq --no-install-recommends \
    && rm -rf /var/lib/apt/lists/*
# Pebble is a service manager that Ubuntu's base image ships and that this image never runs: the app is started
# directly (see ENTRYPOINT). It is a Go program that no package owns, so "apt-get upgrade" never updates it, and
# vulnerabilities in the Go version it was built with stay until the base image is rebuilt.
RUN rm /usr/bin/pebble
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
WORKDIR /app
COPY --link --from=publish /app .
USER $APP_UID
ENTRYPOINT ["./MovieInfoBackend"]
