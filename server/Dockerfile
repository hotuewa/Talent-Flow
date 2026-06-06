# ── Build ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Najpierw manifesty — warstwa restore cache'uje się, gdy kod się zmienia a zależności nie.
COPY Directory.Build.props ./
COPY src/TalentFlow.Domain/TalentFlow.Domain.csproj             src/TalentFlow.Domain/
COPY src/TalentFlow.Application/TalentFlow.Application.csproj   src/TalentFlow.Application/
COPY src/TalentFlow.Infrastructure/TalentFlow.Infrastructure.csproj src/TalentFlow.Infrastructure/
COPY src/TalentFlow.Api/TalentFlow.Api.csproj                   src/TalentFlow.Api/
RUN dotnet restore src/TalentFlow.Api/TalentFlow.Api.csproj

COPY src/ src/
RUN dotnet publish src/TalentFlow.Api/TalentFlow.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Nasłuch na 8080 (bez roota, zgodnie z konwencją obrazów .NET).
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

ENTRYPOINT ["dotnet", "TalentFlow.Api.dll"]
