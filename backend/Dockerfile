# Fashire API image. Build context: ./backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Fashire.slnx ./
COPY src/Shared/*.csproj src/Shared/
COPY src/Host.Api/*.csproj src/Host.Api/
COPY src/Modules/Identity/*.csproj src/Modules/Identity/
COPY src/Modules/Portfolio/*.csproj src/Modules/Portfolio/
COPY src/Modules/Jobs/*.csproj src/Modules/Jobs/
COPY src/Modules/Chat/*.csproj src/Modules/Chat/
COPY src/Modules/Contracts/*.csproj src/Modules/Contracts/
COPY src/Modules/Billing/*.csproj src/Modules/Billing/
COPY src/Modules/AiAssistant/*.csproj src/Modules/AiAssistant/
RUN dotnet restore src/Host.Api/Fashire.Host.Api.csproj
COPY src/ src/
RUN dotnet publish src/Host.Api/Fashire.Host.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# Fonts for the "PREVIEW - PLATFORM ESCROW" watermark text (without them the service falls back to hatch lines).
RUN apt-get update && apt-get install -y --no-install-recommends fonts-dejavu-core libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000
USER $APP_UID
ENTRYPOINT ["dotnet", "Fashire.Host.Api.dll"]
