import { Link } from "react-router-dom";
import { Button, Card } from "../components/ui";
import { useAuth } from "../auth/AuthContext";

export default function HomePage() {
  const { user } = useAuth();

  return (
    <div className="space-y-16">
      <section className="relative overflow-hidden rounded-3xl bg-gradient-to-br from-indigo-600 via-violet-600 to-fuchsia-600 px-8 py-16 text-white shadow-xl">
        <div className="relative z-10 max-w-2xl">
          <h1 className="text-4xl font-extrabold leading-tight sm:text-5xl">
            Pokaż, co potrafisz. Znajdź perełki.
          </h1>
          <p className="mt-4 text-lg text-indigo-100">
            TalentFlow łączy firmy z kandydatami przez realne zadania — oceniamy działania, nie papierki.
          </p>
          <div className="mt-8 flex flex-wrap gap-3">
            <Link to="/challenges">
              <Button className="bg-white text-indigo-700 hover:bg-indigo-50">Przeglądaj zadania</Button>
            </Link>
            {!user && (
              <Link to="/register">
                <Button className="bg-indigo-500/40 text-white ring-1 ring-white/40 hover:bg-indigo-500/60">
                  Załóż konto
                </Button>
              </Link>
            )}
          </div>
        </div>
        <div className="pointer-events-none absolute -right-16 -top-16 h-72 w-72 rounded-full bg-white/10 blur-2xl" />
      </section>

      <section className="grid gap-4 sm:grid-cols-3">
        {[
          { k: "Zadania zamiast CV", v: "Decyduje rozwiązanie, nie lista słów kluczowych." },
          { k: "Obiektywna ocena", v: "Punktacja i decyzja oparte na realnej pracy kandydata." },
          { k: "Zgodność z RODO", v: "Zgody, eksport i usunięcie danych w zasięgu jednego kliknięcia." },
        ].map((f) => (
          <Card key={f.k}>
            <h3 className="font-bold text-slate-900">{f.k}</h3>
            <p className="mt-1 text-sm text-slate-600">{f.v}</p>
          </Card>
        ))}
      </section>

      <section>
        <h2 className="text-center text-2xl font-bold text-slate-900">Jak to działa</h2>
        <div className="mt-8 grid gap-6 md:grid-cols-3">
          {[
            { n: 1, t: "Firma publikuje zadanie", d: "Opis, poziom trudności i wymagane umiejętności. Plan subskrypcji decyduje o liczbie aktywnych zadań." },
            { n: 2, t: "Kandydat zgłasza rozwiązanie", d: "Link do repozytorium lub demo plus notatka. Profil umiejętności rośnie z każdym zgłoszeniem." },
            { n: 3, t: "Firma ocenia i zaprasza", d: "Punktacja, komentarz i decyzja: do krótkiej listy, akceptacja lub odrzucenie. Kandydat widzi status." },
          ].map((s) => (
            <div key={s.n} className="relative">
              <span className="grid h-10 w-10 place-items-center rounded-full bg-indigo-600 font-bold text-white">
                {s.n}
              </span>
              <h3 className="mt-3 font-bold text-slate-900">{s.t}</h3>
              <p className="mt-1 text-sm text-slate-600">{s.d}</p>
            </div>
          ))}
        </div>
      </section>

      <section className="grid gap-6 md:grid-cols-2">
        <Card>
          <h2 className="text-xl font-bold text-slate-900">Dla firm</h2>
          <p className="mt-2 text-slate-600">
            Publikuj zadania, zbieraj rozwiązania i oceniaj kandydatów po tym, co naprawdę umieją.
          </p>
          <ul className="mt-4 space-y-2 text-sm text-slate-600">
            <li>• Twórz i publikuj wyzwania</li>
            <li>• Przeglądaj i oceniaj zgłoszenia</li>
            <li>• Wyszukuj kandydatów po umiejętnościach</li>
            <li>• Zapraszaj rekruterów do zespołu</li>
            <li>• Zarządzaj subskrypcją (Free / Pro / Enterprise)</li>
          </ul>
        </Card>
        <Card>
          <h2 className="text-xl font-bold text-slate-900">Dla kandydatów</h2>
          <p className="mt-2 text-slate-600">
            Rozwiązuj zadania od firm, buduj profil umiejętności i daj się odkryć.
          </p>
          <ul className="mt-4 space-y-2 text-sm text-slate-600">
            <li>• Przeglądaj otwarte zadania</li>
            <li>• Zgłaszaj rozwiązania (link do repo / demo)</li>
            <li>• Buduj profil i listę umiejętności z poziomami</li>
            <li>• Śledź status swoich zgłoszeń</li>
            <li>• Pełna kontrola nad danymi (RODO)</li>
          </ul>
        </Card>
      </section>

      {!user && (
        <section className="rounded-3xl bg-slate-900 px-8 py-12 text-center text-white">
          <h2 className="text-2xl font-bold">Gotowy, by zacząć?</h2>
          <p className="mt-2 text-slate-300">Załóż konto kandydata lub firmy w mniej niż minutę.</p>
          <div className="mt-6 flex justify-center gap-3">
            <Link to="/register">
              <Button className="bg-white text-slate-900 hover:bg-slate-100">Załóż konto</Button>
            </Link>
            <Link to="/login">
              <Button className="bg-white/10 text-white ring-1 ring-white/30 hover:bg-white/20">Zaloguj się</Button>
            </Link>
          </div>
        </section>
      )}
    </div>
  );
}
