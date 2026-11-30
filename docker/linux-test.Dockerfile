# Linux test image for QMM: the .NET 10 SDK plus everything the default tests need on Linux.
# Used by docker/compose.yaml (locally, also on Windows with Docker Desktop) and by the Linux CI job.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble

# Set to false where Playwright's browser download is blocked; then mount a Chromium build, point
# QMM_CHROMIUM_EXECUTABLE at it and set QMM_SKIP_WEBKIT=1 (see compose.yaml).
ARG INSTALL_PLAYWRIGHT_BROWSERS=true
ARG PLAYWRIGHT_VERSION=1.65.1

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright

# Xvfb for the smoke tests (a real window), WebKitGTK for the Linux web view, lib32gcc-s1 for SteamCMD,
# and the X11/font libraries Avalonia needs.
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        xvfb xauth \
        libwebkit2gtk-4.1-0 \
        lib32gcc-s1 \
        libx11-6 libice6 libsm6 libfontconfig1 fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*

# Playwright's system dependencies (and, by default, its Chromium and WebKit builds) for the WebScript tests.
RUN mkdir /tmp/pw && cd /tmp/pw \
    && dotnet new console --output . >/dev/null \
    && dotnet add package Microsoft.Playwright --version "${PLAYWRIGHT_VERSION}" >/dev/null \
    && dotnet build -c Release -o out >/dev/null \
    && pwsh out/playwright.ps1 install-deps chromium webkit \
    && if [ "${INSTALL_PLAYWRIGHT_BROWSERS}" = "true" ]; then pwsh out/playwright.ps1 install chromium webkit; fi \
    && cd / && rm -rf /tmp/pw /root/.nuget/packages \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /work
