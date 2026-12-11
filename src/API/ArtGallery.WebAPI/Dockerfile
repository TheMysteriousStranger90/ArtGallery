FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

# Writable locations for the non-root "app" user (UID $APP_UID) that the .NET images provide.
# Data Protection keys live in a volume mounted at DataProtection__KeysPath; creating the folder here
# with the right owner lets Docker initialise a new named volume with that owner.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /app/logs \
    && chown -R $APP_UID:$APP_UID /home/app/.aspnet /app/logs

WORKDIR /app
USER $APP_UID
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["global.json", "nuget.config", "Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/API/ArtGallery.WebAPI/ArtGallery.WebAPI.csproj", "src/API/ArtGallery.WebAPI/"]
COPY ["src/Infrastructure/ArtGallery.Persistence/ArtGallery.Persistence.csproj", "src/Infrastructure/ArtGallery.Persistence/"]
COPY ["src/Core/ArtGallery.Application/ArtGallery.Application.csproj", "src/Core/ArtGallery.Application/"]
COPY ["src/Core/ArtGallery.Domain/ArtGallery.Domain.csproj", "src/Core/ArtGallery.Domain/"]
COPY ["src/Infrastructure/ArtGallery.Infrastructure/ArtGallery.Infrastructure.csproj", "src/Infrastructure/ArtGallery.Infrastructure/"]
COPY ["src/Infrastructure/ArtGallery.Identity/ArtGallery.Identity.csproj", "src/Infrastructure/ArtGallery.Identity/"]
RUN dotnet restore "src/API/ArtGallery.WebAPI/ArtGallery.WebAPI.csproj"
COPY . .
WORKDIR "/src/src/API/ArtGallery.WebAPI"
RUN dotnet build "ArtGallery.WebAPI.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ArtGallery.WebAPI.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ArtGallery.WebAPI.dll"]
