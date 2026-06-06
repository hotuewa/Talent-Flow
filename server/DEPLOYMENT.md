# Deployment & Ops — TalentFlow API

## 1. Lokalnie (Docker — najszybciej)

```bash
cd server
docker compose up --build
```

- API: `http://localhost:5000` (Swagger: `/swagger`, health: `/health`, readiness: `/health/ready`)
- SQL Server: `localhost:1433` (sa / `Your_strong_Pass123` — tylko dev)
- Migracje aplikują się automatycznie na starcie (`Database__MigrateOnStartup=true` w compose).

Zatrzymanie: `docker compose down` (z danymi: `docker compose down -v`).

## 2. Lokalnie (bez Dockera)

```bash
cd server
dotnet user-secrets --project src/TalentFlow.Api set "ConnectionStrings:Default" "<connection-string>"
dotnet user-secrets --project src/TalentFlow.Api set "Jwt:SigningKey" "<losowy-sekret-min-32-bajty>"
dotnet ef database update --project src/TalentFlow.Infrastructure --startup-project src/TalentFlow.Api
cd src/TalentFlow.Api && dotnet watch run
```

## 3. Zmienne konfiguracyjne (env / Key Vault)

.NET mapuje zagnieżdżenie przez `__` (np. `Jwt__SigningKey`).

| Klucz | Opis | Sekret? |
|---|---|---|
| `ConnectionStrings__Default` | Connection string do Azure SQL / SQL Server | ✅ |
| `Jwt__SigningKey` | Klucz HMAC ≥32 bajty (256-bit) | ✅ |
| `Jwt__Issuer`, `Jwt__Audience` | Wystawca / odbiorca tokenu | — |
| `Jwt__AccessTokenMinutes` (15), `Jwt__RefreshTokenDays` (7) | TTL tokenów | — |
| `Cors__AllowedOrigins__0` | Dozwolone originy SPA (prod: jawna lista) | — |
| `Security__EnablePwnedPasswordCheck` (true) | Screening haseł HaveIBeenPwned | — |
| `RateLimiting__Enabled` (true), `RateLimiting__PermitLimit` (100), `RateLimiting__AuthPermitLimit` (10) | Limity | — |
| `Database__MigrateOnStartup` (false) | Migracje na starcie (compose=true; prod patrz niżej) | — |
| `App__FrontendBaseUrl` | Bazowy URL SPA do linków w mailach | — |

## 4. Azure (rekomendowana ścieżka)

- **Azure App Service for Containers** (lub App Service .NET 10) — host API.
- **Azure SQL Database** — baza; connection string w **Key Vault**, referencja w App Service Configuration.
- **Azure Key Vault** — `Jwt:SigningKey`, `ConnectionStrings:Default`. App Service czyta przez Managed Identity / Key Vault references.
- **Application Insights** — telemetria/logi (dodać sink Serilog → App Insights).
- **Azure Front Door / App Gateway** (opcjonalnie) — TLS, WAF.

### Migracje w prod (wielo-instancyjnie)
NIE zostawiaj `Database__MigrateOnStartup=true` przy wielu instancjach (race). Uruchom jako **osobny krok** w pipeline przed deploymentem:
```bash
dotnet ef database update --project src/TalentFlow.Infrastructure --startup-project src/TalentFlow.Api --connection "<prod-connection>"
```
albo wygeneruj skrypt: `dotnet ef migrations script --idempotent -o migrate.sql` i wykonaj go kontrolowanie.

### DataProtection (ważne!)
Domyślnie klucze DataProtection są efemeryczne → tokeny resetu/potwierdzenia e-maila przestają działać po restarcie i nie działają między instancjami. W prod skonfiguruj trwały key ring (Azure Blob + Key Vault):
```csharp
builder.Services.AddDataProtection()
    .PersistKeysToAzureBlobStorage(...)
    .ProtectKeysWithAzureKeyVault(...);
```

### ForwardedHeaders
Za Front Door/App Gateway skonfiguruj zaufane proxy, by rate limiting widział realne IP (`KnownNetworks`/`KnownProxies`).

## 5. Checklista produkcyjna

- [ ] HTTPS wymuszony (App Service "HTTPS Only"), HSTS aktywne (jest w nie-Development).
- [ ] Sekrety wyłącznie w Key Vault / env — nigdy w gicie (`.env`, User Secrets poza repo).
- [ ] `ASPNETCORE_ENVIRONMENT=Production` (wyłącza Swagger, włącza HSTS).
- [ ] CORS: jawna lista origin SPA (bez `*`).
- [ ] `Jwt__SigningKey` losowy ≥32 bajty, rotowany; rotacja unieważnia istniejące tokeny — zaplanuj.
- [ ] DataProtection — trwały key ring (Blob + Key Vault).
- [ ] Migracje jako osobny krok pipeline (nie na starcie instancji).
- [ ] Backupy Azure SQL: PITR 7–35 dni + geo-redundancja; okresowy test odtworzenia.
- [ ] Application Insights / alerty; Serilog → App Insights.
- [ ] Rate limiting + ForwardedHeaders skonfigurowane za proxy.
- [ ] `Security__EnablePwnedPasswordCheck=true`.
- [ ] Przegląd zależności: `dotnet list package --vulnerable` w CI + Dependabot.
- [ ] RODO: realny dostawca e-mail (SendGrid/SMTP) zamiast stub-loggera; DPA z Azure/Stripe/dostawcą maila.
