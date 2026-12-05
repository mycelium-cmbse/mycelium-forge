# ---------- Build stage ----------
# Base images are pinned by digest so the same commit always builds from the same inputs; the tag
# is kept for readability. Dependabot proposes the digest updates.
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:cf3f65c82e25016f002204a1940137934f5a368b4fa7084b6b744b08a4832eff AS build

WORKDIR /src

# Copy project files first so restore is cached independently of source changes.
# Directory.Build.targets carries the Tailwind build (DD-08) and is imported by every project, so it
# has to be present for the restore as well as for the publish; without it wwwroot/css/app.css is
# never generated and the image serves the interface unstyled.
COPY Mycelium.Forge/Mycelium.Forge.csproj ./Mycelium.Forge/
COPY Mycelium.Forge.Common/Mycelium.Forge.Common.csproj ./Mycelium.Forge.Common/
COPY Mycelium.Forge.Dal/Mycelium.Forge.Dal.csproj ./Mycelium.Forge.Dal/
COPY Mycelium.Forge.Extractors/Mycelium.Forge.Extractors.csproj ./Mycelium.Forge.Extractors/
COPY Mycelium.Forge.Orm/Mycelium.Forge.Orm.csproj ./Mycelium.Forge.Orm/
COPY Mycelium.Forge.Outbox/Mycelium.Forge.Outbox.csproj ./Mycelium.Forge.Outbox/
COPY Mycelium.Forge.Serializer.Json/Mycelium.Forge.Serializer.Json.csproj ./Mycelium.Forge.Serializer.Json/
COPY Mycelium.Forge.Storage/Mycelium.Forge.Storage.csproj ./Mycelium.Forge.Storage/
COPY Directory.Build.targets Nuget.Config ./

RUN dotnet restore Mycelium.Forge/Mycelium.Forge.csproj

# Copy the rest of the source
COPY Mycelium.Forge/ ./Mycelium.Forge/
COPY Mycelium.Forge.Common/ ./Mycelium.Forge.Common/
COPY Mycelium.Forge.Dal/ ./Mycelium.Forge.Dal/
COPY Mycelium.Forge.Extractors/ ./Mycelium.Forge.Extractors/
COPY Mycelium.Forge.Orm/ ./Mycelium.Forge.Orm/
COPY Mycelium.Forge.Outbox/ ./Mycelium.Forge.Outbox/
COPY Mycelium.Forge.Serializer.Json/ ./Mycelium.Forge.Serializer.Json/
COPY Mycelium.Forge.Storage/ ./Mycelium.Forge.Storage/

# Run BuildTailwind standalone so wwwroot/css/app.css exists on disk before any MSBuild invocation
# that discovers static web assets - discovering the file and generating it in the same `dotnet
# build`/`publish` can race, silently shipping the image without it.
RUN dotnet msbuild Mycelium.Forge/Mycelium.Forge.csproj -t:BuildTailwind -p:Configuration=Release

RUN dotnet publish Mycelium.Forge/Mycelium.Forge.csproj -c Release -o /app/publish /p:UseAppHost=false

RUN test -s /app/publish/wwwroot/css/app.css.gz \
    && grep -q "css/app.css" /app/publish/Mycelium.Forge.staticwebassets.endpoints.json \
    || (echo "app.css is missing from the published static web assets" && exit 1)

RUN test -s /app/publish/wwwroot/_framework/blazor.web.js \
    || (echo "blazor.web.js is missing from the publish output" && exit 1)


# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:446dbac5f41166b69462c29c109999b5bfc893993c4fe112cfe4a25e953272c5 AS final

WORKDIR /app

# Npgsql (F-07, DD-18) probes for libgssapi_krb5 at startup to support GSSAPI authentication, which
# this image otherwise lacks - harmless (password auth still works) but logs a scary-looking warning
# on every start without it.
#
# ASP.NET Core keeps its data-protection keys in /home/app/.aspnet; they sign the sign-in cookie and
# antiforgery tokens. The directory is created up front and owned by the image's non-root user so
# that a volume mounted on it is writable, which keeps users signed in when the container is replaced.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R "$APP_UID" /home/app/.aspnet

COPY --from=build /app/publish .

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

# Drop root for the running process. The aspnet base image ships a non-root "app" user and exposes
# its UID as APP_UID; it is set after apt-get, which needs root. Port 8080 needs no privilege to bind.
# Runtime writes go to /tmp (upload staging) and /home/app (ASP.NET Core data-protection keys).
USER $APP_UID

ENTRYPOINT ["dotnet", "Mycelium.Forge.dll"]
