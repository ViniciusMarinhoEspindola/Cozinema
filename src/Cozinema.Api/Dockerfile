# Build context: repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:044eb0d119adb0b9f8a2a9ad039742d61aa70ff17a8e9d67648464250da0193e AS build
WORKDIR /repo

COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Cozinema.Domain/*.csproj src/Cozinema.Domain/packages.lock.json src/Cozinema.Domain/
COPY src/Cozinema.Application/*.csproj src/Cozinema.Application/packages.lock.json src/Cozinema.Application/
COPY src/Cozinema.Infrastructure/*.csproj src/Cozinema.Infrastructure/packages.lock.json src/Cozinema.Infrastructure/
COPY src/Cozinema.Api/*.csproj src/Cozinema.Api/packages.lock.json src/Cozinema.Api/
RUN dotnet restore src/Cozinema.Api/Cozinema.Api.csproj --locked-mode

COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Cozinema.Api/Cozinema.Api.csproj --no-restore --configuration Release --output /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine@sha256:9dd98219c969bce690111b002347724bbcb903c4604ec3bd09b452ed640b816a
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Cozinema.Api.dll"]
