// Demo data seeder for TalentFlow — populates the running API at localhost:5000
// so every screen has realistic content for the overview recording.
import { execSync } from "node:child_process";

const BASE = process.env.API_BASE ?? "http://localhost:5000/api/v1";
const PASS = "Demo2026Talent!flow"; // 12+, uppercase, digit, special — unique enough for HIBP
const COMPOSE = "docker compose"; // uruchamiaj z katalogu server/ (znajdzie docker-compose.yml)

const consents = [
  { type: "Privacy", granted: true },
  { type: "TermsOfService", granted: true },
  { type: "Marketing", granted: true },
];

async function req(method, path, { body, token } = {}) {
  const headers = { "Content-Type": "application/json" };
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await fetch(BASE + path, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }
  if (!res.ok) throw new Error(`${method} ${path} -> ${res.status}: ${text}`);
  return data;
}

async function login(email) {
  const r = await req("POST", "/auth/login", { body: { email, password: PASS } });
  return { token: r.accessToken, user: r.user };
}

async function registerCompany(email, firstName, lastName, companyName, dob) {
  try {
    await req("POST", "/auth/register/company", {
      body: { email, password: PASS, firstName, lastName, dateOfBirth: dob, consents, companyName },
    });
  } catch (e) {
    if (!String(e).includes("409")) throw e;
  }
  const { token, user } = await login(email);
  console.log(`  company ${companyName} (${email}) companyId=${user.companyId}`);
  return { token, companyId: user.companyId, name: companyName };
}

async function registerCandidate(email, firstName, lastName, dob) {
  try {
    await req("POST", "/auth/register/candidate", {
      body: { email, password: PASS, firstName, lastName, dateOfBirth: dob, consents },
    });
  } catch (e) {
    if (!String(e).includes("409")) throw e;
  }
  const { token, user } = await login(email);
  console.log(`  candidate ${firstName} ${lastName} (${email}) userId=${user.id}`);
  return { token, userId: user.id, name: `${firstName} ${lastName}` };
}

function sql(query) {
  const cmd = `${COMPOSE} exec -T db /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Your_strong_Pass123" -C -b -d TalentFlow -Q "${query.replace(/"/g, '\\"')}"`;
  const out = execSync(cmd, { stdio: ["ignore", "pipe", "pipe"] }).toString();
  if (out.trim()) console.log("  sql:", out.trim());
  return out;
}

async function main() {
  // 0) Skills (przez SQL — tworzenie umiejętności wymaga roli Admin w API)
  console.log("Seeding skills (SQL)...");
  const skillRows = [
    ["C#", "c-sharp"], [".NET", "dotnet"], ["ASP.NET Core", "aspnet-core"],
    ["Entity Framework", "entity-framework"], ["React", "react"], ["TypeScript", "typescript"],
    ["JavaScript", "javascript"], ["SQL Server", "sql-server"], ["PostgreSQL", "postgresql"],
    ["Azure", "azure"], ["Docker", "docker"], ["Kubernetes", "kubernetes"], ["Python", "python"],
    ["Node.js", "nodejs"], ["REST API", "rest-api"], ["GraphQL", "graphql"], ["Vue", "vue"],
    ["Angular", "angular"], ["Go", "go"], ["Rust", "rust"], ["Tailwind CSS", "tailwind-css"],
    ["UX Design", "ux-design"], ["Data Analysis", "data-analysis"], ["Machine Learning", "machine-learning"],
  ];
  const skillValues = skillRows.map(([n, s]) => `('${n}','${s}')`).join(",");
  sql(
    `SET NOCOUNT ON; IF NOT EXISTS (SELECT 1 FROM Skills) INSERT INTO Skills (Id, Name, Slug) SELECT NEWID(), v.n, v.s FROM (VALUES ${skillValues}) AS v(n, s); SELECT CAST(COUNT(*) AS VARCHAR)+' skills' FROM Skills;`,
  );

  // 1) Companies
  console.log("Registering companies...");
  const cloudnest = await registerCompany("anna.kowalska@cloudnest.dev", "Anna", "Kowalska", "CloudNest", "1990-04-12");
  const pixelforge = await registerCompany("marek.lewandowski@pixelforge.io", "Marek", "Lewandowski", "PixelForge Studio", "1988-09-03");
  const datapulse = await registerCompany("katarzyna.wojcik@datapulse.ai", "Katarzyna", "Wójcik", "DataPulse", "1992-01-27");
  const companies = [cloudnest, pixelforge, datapulse];

  // 2) Give every company an active Enterprise subscription so they can publish many challenges
  console.log("Granting Enterprise subscriptions (SQL)...");
  const values = companies
    .map((c) => `(NEWID(), '${c.companyId}', 2, 2, 'Demo', SYSUTCDATETIME())`)
    .join(", ");
  sql(
    `SET NOCOUNT ON; DELETE FROM Subscriptions; INSERT INTO Subscriptions (Id, CompanyId, [Plan], Status, Provider, UpdatedAt) VALUES ${values}; SELECT CAST(COUNT(*) AS VARCHAR)+' subscriptions' FROM Subscriptions;`,
  );

  // 3) Skill name -> id map
  const skillList = await req("GET", "/skills", { token: cloudnest.token });
  const skill = (name) => {
    const s = skillList.find((x) => x.name.toLowerCase() === name.toLowerCase());
    if (!s) throw new Error(`skill not found: ${name}`);
    return s.id;
  };

  // 4) Candidates + profiles + skills
  console.log("Registering candidates + profiles...");
  const candidateDefs = [
    {
      email: "jan.nowak@example.com", first: "Jan", last: "Nowak", dob: "1996-06-15",
      headline: "Backend .NET Developer", city: "Warszawa", years: 5,
      bio: "Backendowiec z pasją do czystej architektury. Buduję wydajne API w .NET i dbam o jakość kodu.",
      skills: [["C#", "Advanced"], ["ASP.NET Core", "Advanced"], ["SQL Server", "Intermediate"], ["Docker", "Intermediate"]],
    },
    {
      email: "magda.wisniewska@example.com", first: "Magdalena", last: "Wiśniewska", dob: "1998-02-08",
      headline: "Frontend Engineer (React / TypeScript)", city: "Kraków", years: 4,
      bio: "Tworzę dopracowane interfejsy w React. Lubię, gdy UI jest szybkie, dostępne i ładne.",
      skills: [["React", "Advanced"], ["TypeScript", "Advanced"], ["Tailwind CSS", "Intermediate"], ["JavaScript", "Advanced"]],
    },
    {
      email: "piotr.zielinski@example.com", first: "Piotr", last: "Zieliński", dob: "1993-11-22",
      headline: "Fullstack Developer", city: "Wrocław", years: 6,
      bio: "Od bazy danych po frontend. Najlepiej czuję się dowożąc całe funkcje end-to-end.",
      skills: [["C#", "Intermediate"], ["React", "Intermediate"], ["Node.js", "Advanced"], ["PostgreSQL", "Intermediate"]],
    },
    {
      email: "ola.kaminska@example.com", first: "Aleksandra", last: "Kamińska", dob: "1999-07-30",
      headline: "Data Scientist", city: "Gdańsk", years: 3,
      bio: "Zamieniam dane w decyzje. Modele predykcyjne, analiza i wizualizacja to mój żywioł.",
      skills: [["Python", "Advanced"], ["Machine Learning", "Advanced"], ["Data Analysis", "Advanced"]],
    },
    {
      email: "tomasz.wojcik@example.com", first: "Tomasz", last: "Wójcik", dob: "1989-03-17",
      headline: "DevOps / Platform Engineer", city: "Poznań", years: 7,
      bio: "Automatyzuję wszystko, co się da. Kubernetes, CI/CD i chmura bez tajemnic.",
      skills: [["Docker", "Advanced"], ["Kubernetes", "Advanced"], ["Azure", "Advanced"], ["Go", "Intermediate"]],
    },
    {
      email: "karolina.szymanska@example.com", first: "Karolina", last: "Szymańska", dob: "2002-12-05",
      headline: "Junior Frontend Developer", city: "Łódź", years: 1,
      bio: "Świeżo po bootcampie, głodna wiedzy. Buduję pierwsze produkcyjne komponenty w React.",
      skills: [["JavaScript", "Intermediate"], ["React", "Beginner"], ["TypeScript", "Beginner"]],
    },
  ];

  const candidates = {};
  for (const d of candidateDefs) {
    const c = await registerCandidate(d.email, d.first, d.last, d.dob);
    await req("PUT", "/candidates/me", {
      token: c.token,
      body: {
        headline: d.headline, bio: d.bio, locationCity: d.city,
        yearsOfExperience: d.years, isOpenToWork: true, visibility: "Public",
      },
    });
    await req("PUT", "/candidates/me/skills", {
      token: c.token,
      body: { skills: d.skills.map(([n, lvl]) => ({ skillId: skill(n), level: lvl })) },
    });
    candidates[d.email] = c;
  }

  // 5) Challenges (created + published)
  console.log("Creating + publishing challenges...");
  const challengeDefs = [
    { co: cloudnest, title: "Zbuduj REST API z paginacją i cache", diff: "Mid",
      desc: "Zaprojektuj i zaimplementuj REST API dla katalogu produktów: paginacja, filtrowanie, sortowanie oraz cache odpowiedzi. Oczekujemy testów i opisu decyzji architektonicznych.",
      skills: ["C#", "ASP.NET Core", "REST API", "SQL Server"] },
    { co: cloudnest, title: "Mikroserwis w kontenerze na Azure", diff: "Senior",
      desc: "Przygotuj mikroserwis skonteneryzowany w Dockerze, gotowy do wdrożenia na Azure (AKS). Liczy się health-check, logowanie i konfiguracja przez zmienne środowiskowe.",
      skills: ["Docker", "Azure", "Kubernetes", ".NET"] },
    { co: cloudnest, title: "Optymalizacja zapytań w EF Core", diff: "Mid",
      desc: "Mamy wolny endpoint raportowy. Zoptymalizuj zapytania EF Core (projekcje, indeksy, N+1) i udokumentuj zysk wydajności na przykładowych danych.",
      skills: ["Entity Framework", "SQL Server", "C#"] },
    { co: pixelforge, title: "Dashboard analityczny w React", diff: "Mid",
      desc: "Zbuduj responsywny dashboard z wykresami i filtrami na podstawie dostarczonego API. Oceniamy strukturę komponentów, stan i jakość UX.",
      skills: ["React", "TypeScript", "Tailwind CSS"] },
    { co: pixelforge, title: "Komponentowy design system", diff: "Senior",
      desc: "Zaprojektuj mały design system (Button, Input, Modal, Toast) z dokumentacją i wariantami. Dostępność (a11y) i spójność to podstawa.",
      skills: ["React", "TypeScript", "UX Design"] },
    { co: pixelforge, title: "Migracja widoku z Vue do React", diff: "Mid",
      desc: "Przepisz dostarczony widok z Vue na React zachowując zachowanie i poprawiając czytelność kodu. Opisz napotkane różnice.",
      skills: ["Vue", "React", "JavaScript"] },
    { co: datapulse, title: "Pipeline ML do predykcji churn", diff: "Senior",
      desc: "Na bazie zbioru klientów zbuduj pipeline ML przewidujący rezygnację (churn): przygotowanie danych, trening, ewaluacja i krótki raport z wnioskami.",
      skills: ["Python", "Machine Learning", "Data Analysis"] },
    { co: datapulse, title: "API GraphQL nad hurtownią danych", diff: "Mid",
      desc: "Zaprojektuj schemat GraphQL i resolvery nad przykładową hurtownią. Liczy się modelowanie typów, paginacja i sensowne ograniczenia zapytań.",
      skills: ["GraphQL", "Node.js", "PostgreSQL"] },
  ];

  const challenges = [];
  for (const ch of challengeDefs) {
    const created = await req("POST", "/challenges", {
      token: ch.co.token,
      body: {
        title: ch.title, description: ch.desc, difficulty: ch.diff,
        deadline: null, skillIds: ch.skills.map(skill),
      },
    });
    await req("POST", `/challenges/${created.id}/publish`, { token: ch.co.token });
    challenges.push({ id: created.id, title: ch.title, co: ch.co });
    console.log(`  published: ${ch.title}`);
  }

  const byTitle = (t) => challenges.find((c) => c.title === t);

  // 6) Submissions (candidate -> challenge)
  console.log("Creating submissions...");
  const submissionDefs = [
    { email: "jan.nowak@example.com", title: "Zbuduj REST API z paginacją i cache", url: "https://github.com/jannowak/products-api", notes: "Rozwiązanie z testami integracyjnymi i Redis cache." },
    { email: "jan.nowak@example.com", title: "Optymalizacja zapytań w EF Core", url: "https://github.com/jannowak/efcore-perf", notes: "Skróciłem czas raportu z 4s do 180ms." },
    { email: "piotr.zielinski@example.com", title: "Zbuduj REST API z paginacją i cache", url: "https://github.com/pzielinski/catalog-api", notes: "Paginacja keyset + filtrowanie." },
    { email: "tomasz.wojcik@example.com", title: "Mikroserwis w kontenerze na Azure", url: "https://github.com/twojcik/aks-microservice", notes: "Helm chart + GitHub Actions do AKS." },
    { email: "magda.wisniewska@example.com", title: "Dashboard analityczny w React", url: "https://github.com/mwisniewska/analytics-dashboard", notes: "Recharts + React Query, pełna responsywność." },
    { email: "magda.wisniewska@example.com", title: "Komponentowy design system", url: "https://github.com/mwisniewska/ui-kit", notes: "Storybook + testy a11y." },
    { email: "karolina.szymanska@example.com", title: "Migracja widoku z Vue do React", url: "https://github.com/kszymanska/vue-to-react", notes: "Pierwsza migracja — sporo się nauczyłam!" },
    { email: "karolina.szymanska@example.com", title: "Dashboard analityczny w React", url: "https://github.com/kszymanska/mini-dashboard", notes: "Wersja podstawowa, bez zaawansowanych filtrów." },
    { email: "ola.kaminska@example.com", title: "Pipeline ML do predykcji churn", url: "https://github.com/okaminska/churn-pipeline", notes: "ROC AUC 0.89, scikit-learn + opis cech." },
    { email: "piotr.zielinski@example.com", title: "API GraphQL nad hurtownią danych", url: "https://github.com/pzielinski/graphql-warehouse", notes: "Apollo Server + DataLoader." },
  ];

  const submissions = [];
  for (const s of submissionDefs) {
    const cand = candidates[s.email];
    const ch = byTitle(s.title);
    const sub = await req("POST", `/challenges/${ch.id}/submissions`, {
      token: cand.token,
      body: { solutionUrl: s.url, notes: s.notes },
    });
    submissions.push({ id: sub.id, co: ch.co, title: s.title, email: s.email });
  }
  console.log(`  ${submissions.length} submissions created`);

  // 7) Reviews (company side) — mix of decisions; leave a few unreviewed
  console.log("Creating reviews...");
  const find = (email, title) => submissions.find((s) => s.email === email && s.title === title);
  const reviewDefs = [
    { email: "jan.nowak@example.com", title: "Zbuduj REST API z paginacją i cache", score: 9, decision: "Accept", comment: "Świetna architektura i testy. Zapraszamy na rozmowę!" },
    { email: "piotr.zielinski@example.com", title: "Zbuduj REST API z paginacją i cache", score: 7, decision: "Shortlist", comment: "Solidne podejście, keyset paging na plus." },
    { email: "jan.nowak@example.com", title: "Optymalizacja zapytań w EF Core", score: 8, decision: "Shortlist", comment: "Bardzo dobry wynik wydajnościowy." },
    { email: "tomasz.wojcik@example.com", title: "Mikroserwis w kontenerze na Azure", score: 10, decision: "Accept", comment: "Wzorcowe wdrożenie na AKS. Idealny kandydat." },
    { email: "magda.wisniewska@example.com", title: "Dashboard analityczny w React", score: 9, decision: "Accept", comment: "Dopracowany UX i czysty kod komponentów." },
    { email: "karolina.szymanska@example.com", title: "Dashboard analityczny w React", score: 5, decision: "Reject", comment: "Dobry start, ale brakuje filtrów i obsługi błędów." },
    { email: "ola.kaminska@example.com", title: "Pipeline ML do predykcji churn", score: 9, decision: "Shortlist", comment: "Mocny model i dobra analiza cech." },
    // magda's design system, karolina's vue->react, piotr's graphql left unreviewed (status Submitted)
  ];
  for (const r of reviewDefs) {
    const sub = find(r.email, r.title);
    if (!sub) continue;
    await req("POST", `/submissions/${sub.id}/reviews`, {
      token: sub.co.token,
      body: { score: r.score, comment: r.comment, decision: r.decision },
    });
  }
  console.log(`  ${reviewDefs.length} reviews created`);

  console.log("\n✅ Seed complete.");
  console.log("Login (hasło dla wszystkich):", PASS);
  console.log("Firma:    anna.kowalska@cloudnest.dev");
  console.log("Kandydat: jan.nowak@example.com");
}

main().catch((e) => {
  console.error("SEED FAILED:", e);
  process.exit(1);
});
