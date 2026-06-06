<div align="center">

# 🌊 TalentFlow

### Oceniamy działania, nie papierki.

Dwustronna platforma talentów: **firmy** publikują realne zadania, a **kandydaci** pokazują, co potrafią, rozwiązując je. Zamiast CV liczy się rozwiązanie.

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)](https://www.docker.com/)

</div>

---

## 📑 Spis treści

- [Czym jest TalentFlow](#-czym-jest-talentflow)
- [Funkcje](#-funkcje)
- [Stos technologiczny](#-stos-technologiczny)
- [Architektura i struktura repozytorium](#-architektura-i-struktura-repozytorium)
- [Wymagania wstępne](#-wymagania-wstępne)
- [🚀 Najszybszy start (Docker)](#-najszybszy-start-docker)
- [🌱 Dane demonstracyjne (seed)](#-dane-demonstracyjne-seed)
- [👤 Konta demo](#-konta-demo)
- [🛠 Uruchomienie lokalne (bez Dockera)](#-uruchomienie-lokalne-bez-dockera)
- [✅ Testy](#-testy)
- [⚙️ Konfiguracja](#️-konfiguracja)
- [🔐 Bezpieczeństwo i RODO](#-bezpieczeństwo-i-rodo)
- [📚 Dodatkowe dokumenty](#-dodatkowe-dokumenty)

---

## 💡 Czym jest TalentFlow

TalentFlow łączy firmy z kandydatami poprzez **zadania (wyzwania)**, a nie życiorysy:

- **Firmy** tworzą zadania (z poziomem trudności i wymaganymi umiejętnościami), zbierają zgłoszenia i oceniają je punktacją oraz decyzją. Mogą też wyszukiwać kandydatów po umiejętnościach i zapraszać rekruterów do zespołu.
- **Kandydaci** przeglądają otwarte zadania, zgłaszają rozwiązania (link do repo / demo), budują profil umiejętności i śledzą status swoich zgłoszeń.

Monetyzacja oparta na **subskrypcji** (Free / Pro / Enterprise), która limituje liczbę aktywnych zadań firmy. Aplikacja jest w pełni w języku polskim i zgodna z **RODO**.

---

## ✨ Funkcje

| Dla firm | Dla kandydatów | Wspólne |
|---|---|---|
| Tworzenie, edycja, publikacja i zamykanie zadań | Przeglądanie i filtrowanie zadań | Uwierzytelnianie (JWT + refresh) |
| Przeglądanie i ocena zgłoszeń (punkty + decyzja) | Zgłaszanie rozwiązań (link + notatka) | Role: Kandydat / Firma / Admin |
| Wyszukiwarka kandydatów (umiejętności, „open to work") | Profil + lista umiejętności z poziomami | Powiadomienia (toasty), obsługa błędów |
| Zespół firmy: zapraszanie rekruterów | Śledzenie statusu zgłoszeń | RODO: zgody, eksport, usunięcie konta |
| Subskrypcja: Free / Pro / Enterprise (Stripe) | Widoczność profilu (publiczny / prywatny) | Walidacja, rate limiting, ProblemDetails |

---

## 🧰 Stos technologiczny

**Backend**
- .NET 10 · ASP.NET Core Web API · EF Core 10 (SQL Server)
- ASP.NET Core Identity + JWT (access 15 min / refresh 7 dni z rotacją i wykrywaniem ponownego użycia)
- Hashowanie haseł **Argon2id** + screening haseł (HaveIBeenPwned)
- Czysta architektura (Domain ← Application ← Infrastructure / Api)
- FluentValidation · Serilog · RFC 9457 ProblemDetails · Rate limiting
- Płatności **Stripe** za abstrakcją `IPaymentGateway` (domyślnie wyłączone, gdy brak kluczy)

**Frontend**
- React 19 · Vite · TypeScript · Tailwind CSS 4 · React Router

**Infrastruktura / testy**
- Docker + Docker Compose (API + SQL Server)
- xUnit · NSubstitute · **Testcontainers** (integracja na realnym SQL Server)

---

## 🏗 Architektura i struktura repozytorium

Monorepo: backend .NET i frontend React.

```
Talent Flow/
├─ client/                     # React + Vite + TypeScript + Tailwind (SPA)
│  └─ src/
│     ├─ api/                  # klient HTTP + typy DTO
│     ├─ auth/                 # kontekst uwierzytelniania
│     ├─ components/           # UI, layout, trasy chronione
│     └─ pages/                # ekrany (firma / kandydat / wspólne)
│
├─ server/
│  ├─ src/
│  │  ├─ TalentFlow.Domain/         # encje, reguły domenowe (bez zależności)
│  │  ├─ TalentFlow.Application/    # przypadki użycia, DTO, interfejsy
│  │  ├─ TalentFlow.Infrastructure/ # EF Core, Identity, repozytoria, integracje
│  │  └─ TalentFlow.Api/            # kontrolery, middleware, kompozycja DI
│  ├─ tests/
│  │  ├─ TalentFlow.UnitTests/
│  │  └─ TalentFlow.IntegrationTests/
│  ├─ docker-compose.yml
│  ├─ Dockerfile
│  └─ seed.mjs                 # skrypt z danymi demo
│
├─ README.md
└─ CONTRIBUTING.md
```

---

## 📋 Wymagania wstępne

| Narzędzie | Wersja | Do czego |
|---|---|---|
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | dowolna aktualna | najszybszy start (API + baza) |
| [Node.js](https://nodejs.org/) | **18+** | frontend oraz skrypt seedujący |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | **10** | tylko dla uruchomienia bez Dockera / testów |
| Git | — | klonowanie repo |

---

## 🚀 Najszybszy start (Docker)

Uruchamia **API + SQL Server** jednym poleceniem (migracje aplikują się automatycznie przy starcie):

```bash
cd server
docker compose up --build
```

| Usługa | Adres |
|---|---|
| API | http://localhost:5000 |
| Swagger (dokumentacja API) | http://localhost:5000/swagger |
| Health check | http://localhost:5000/health |
| SQL Server | `localhost:1433` (user `sa`) |

Następnie w **drugim terminalu** uruchom frontend:

```bash
cd client
npm install      # tylko za pierwszym razem
npm run dev
```

Aplikacja: **http://localhost:3000**

> Zatrzymanie backendu: `docker compose down` (dodaj `-v`, aby wyczyścić też dane bazy).

---

## 🌱 Dane demonstracyjne (seed)

Skrypt wypełnia bazę realistyczną treścią (umiejętności, firmy, kandydaci z profilami, opublikowane zadania, zgłoszenia i oceny) — wszystkie ekrany są wtedy zapełnione.

**Wymaga uruchomionego backendu** (`docker compose up`) oraz Node.js. W osobnym terminalu:

```bash
cd server
node seed.mjs
```

Skrypt jest idempotentny względem kont (istniejące pomija). Aby zacząć od **czystej** bazy:

```bash
cd server
docker compose down -v && docker compose up -d   # świeża baza
node seed.mjs                                     # ponowny seed
```

Co tworzy seed:
- **24** umiejętności · **3** firmy (każda z aktywną subskrypcją Enterprise)
- **6** kandydatów z pełnymi profilami i umiejętnościami
- **8** opublikowanych zadań · **10** zgłoszeń · **7** ocen (różne statusy)

---

## 👤 Konta demo

Po uruchomieniu seeda. **Hasło dla wszystkich kont:** `Demo2026Talent!flow`

| Rola | E-mail | Co zobaczysz |
|---|---|---|
| 🏢 Firma | `anna.kowalska@cloudnest.dev` | zadania, zgłoszenia do oceny, wyszukiwarka kandydatów, zespół, subskrypcja Enterprise |
| 👤 Kandydat | `jan.nowak@example.com` | zgłoszenia ze statusami (*Zaakceptowane*, *Krótka lista*), profil z umiejętnościami |

> Pozostali kandydaci: `magda.wisniewska@example.com`, `piotr.zielinski@example.com`, `ola.kaminska@example.com`, `tomasz.wojcik@example.com`, `karolina.szymanska@example.com`.

---

## 🛠 Uruchomienie lokalne (bez Dockera)

Potrzebujesz lokalnej instancji **SQL Server** oraz **.NET 10 SDK**. Dwa terminale.

### 1. Backend (API)

```bash
cd server
dotnet restore

# Sekrety deweloperskie (tylko za pierwszym razem) — wzór: server/.env.example
dotnet user-secrets --project src/TalentFlow.Api set "ConnectionStrings:Default" "<twój-connection-string>"
dotnet user-secrets --project src/TalentFlow.Api set "Jwt:SigningKey" "<losowy-sekret-min-32-znaki>"

cd src/TalentFlow.Api
dotnet watch run        # Swagger: http://localhost:5000/swagger
```

Migracje aplikują się przy starcie, gdy `Database:MigrateOnStartup=true` (domyślnie w trybie dev). Ręcznie:

```bash
dotnet ef database update --project src/TalentFlow.Infrastructure --startup-project src/TalentFlow.Api
```

### 2. Frontend (Client)

```bash
cd client
npm install
npm run dev             # http://localhost:3000
```

> Adres API, do którego łączy się frontend, ustawiony jest w `client/src/api/client.ts` (`API_BASE`, domyślnie `http://localhost:5000/api/v1`).

---

## ✅ Testy

```bash
# Backend — testy jednostkowe i integracyjne
cd server
dotnet test
```

> Testy integracyjne uruchamiają realny SQL Server w kontenerze przez **Testcontainers** — wymagają działającego Dockera.

```bash
# Frontend — sprawdzenie typów + build + lint
cd client
npm run build
npm run lint
```

---

## ⚙️ Konfiguracja

Konfiguracja przez zmienne środowiskowe (format `Sekcja__Klucz`) lub `appsettings`. Kluczowe ustawienia używane w `docker-compose.yml`:

| Zmienna | Opis | Domyślnie (dev) |
|---|---|---|
| `ConnectionStrings__Default` | connection string do SQL Server | wskazuje na kontener `db` |
| `Jwt__SigningKey` | klucz podpisu JWT (min. 32 znaki) | klucz dev (zmień w produkcji!) |
| `Database__MigrateOnStartup` | automatyczne migracje przy starcie | `true` |
| `RateLimiting__Enabled` | limitowanie liczby żądań | `false` w compose (wygoda demo) |
| `Stripe__SecretKey` / `Stripe__WebhookSecret` | klucze Stripe (opcjonalne) | brak → płatności zwracają `503` |

> ⚠️ W repozytorium są wyłącznie **deweloperskie** wartości lokalne. W produkcji używaj zmiennych środowiskowych / Azure Key Vault — nigdy nie commituj sekretów.

---

## 🔐 Bezpieczeństwo i RODO

- **Hasła** hashowane Argon2id; nowe hasła sprawdzane względem bazy wycieków (HaveIBeenPwned).
- **JWT**: krótki access token (15 min) + refresh token (7 dni) z rotacją i wykrywaniem ponownego użycia; refresh w ciasteczku `HttpOnly`/`Secure`/`SameSite=Strict`.
- **Płatności**: nie dotykamy danych kart — wyłącznie hostowany checkout Stripe (za abstrakcją `IPaymentGateway`).
- **RODO**: zgody (prywatność / regulamin / marketing), eksport danych do JSON oraz usunięcie konta z anonimizacją i unieważnieniem sesji.
- **Pozostałe**: walidacja wejścia (FluentValidation), rate limiting, nagłówki bezpieczeństwa, ustandaryzowane błędy (RFC 9457 ProblemDetails), oceny zgłoszeń niewidoczne dla kandydatów.

---

## 📚 Dodatkowe dokumenty

- 🤝 Zasady współpracy: [CONTRIBUTING.md](./CONTRIBUTING.md)
- ☁️ Wdrożenie (Azure, checklista produkcyjna): [server/DEPLOYMENT.md](./server/DEPLOYMENT.md)

<div align="center">

**TalentFlow** — oceniamy działania, nie papierki. 🌊

</div>
