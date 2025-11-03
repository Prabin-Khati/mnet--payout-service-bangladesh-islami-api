FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081
ENV TZ=Asia/Kuala_Lumpur


FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
USER root  
RUN apt-get -y update && apt-get install -y telnet
ARG BUILD_CONFIGURATION=Release
ARG NPASS
ARG NUNAME

WORKDIR /src

# Configure NuGet sources and credentials
RUN dotnet nuget add source "https://nuget.pkg.github.com/Vanilla-Tech/index.json" \
    --name "vanilla.org" \
    --username $NUNAME \
    --password $NPASS \
    --store-password-in-clear-text

COPY . .
WORKDIR "/src/Payout.Bangladesh.IslamiBank.Api"
RUN dotnet build "./Payout.Bangladesh.IslamiBank.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish

ARG BUILD_CONFIGURATION=Release
ARG NPASS
ARG NUNAME

RUN dotnet publish "./Payout.Bangladesh.IslamiBank.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Payout.Bangladesh.IslamiBank.Api.dll"]
