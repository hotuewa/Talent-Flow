import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";
import { Button, cn } from "./ui";

function NavItem({ to, label }: { to: string; label: string }) {
  return (
    <NavLink
      to={to}
      className={({ isActive }) =>
        cn(
          "rounded-lg px-3 py-2 text-sm font-medium transition",
          isActive ? "bg-indigo-50 text-indigo-700" : "text-slate-600 hover:bg-slate-100",
        )
      }
    >
      {label}
    </NavLink>
  );
}

export default function Layout() {
  const { user, isCandidate, isCompany, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logout();
    navigate("/login");
  };

  return (
    <div className="flex min-h-full flex-col">
      <header className="sticky top-0 z-40 border-b border-slate-200 bg-white/80 backdrop-blur">
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between px-4">
          <NavLink to="/" className="flex items-center gap-2">
            <span className="grid h-8 w-8 place-items-center rounded-lg bg-gradient-to-br from-indigo-500 to-violet-600 text-sm font-bold text-white">
              TF
            </span>
            <span className="text-lg font-bold tracking-tight text-slate-900">TalentFlow</span>
          </NavLink>

          <nav className="hidden items-center gap-1 md:flex">
            <NavItem to="/challenges" label="Zadania" />
            {isCandidate && <NavItem to="/my/submissions" label="Moje zgłoszenia" />}
            {isCandidate && <NavItem to="/my/profile" label="Mój profil" />}
            {isCompany && <NavItem to="/company/challenges" label="Zadania firmy" />}
            {isCompany && <NavItem to="/company/candidates" label="Kandydaci" />}
            {isCompany && <NavItem to="/company/team" label="Zespół" />}
            {isCompany && <NavItem to="/company/billing" label="Subskrypcja" />}
            {!user && <NavItem to="/plans" label="Plany" />}
          </nav>

          <div className="flex items-center gap-3">
            {user ? (
              <>
                <NavLink
                  to="/account"
                  className="hidden text-sm font-medium text-slate-600 hover:text-indigo-700 sm:inline"
                >
                  {user.displayName}
                </NavLink>
                <Button variant="secondary" onClick={handleLogout}>
                  Wyloguj
                </Button>
              </>
            ) : (
              <>
                <NavLink to="/login">
                  <Button variant="ghost">Zaloguj</Button>
                </NavLink>
                <NavLink to="/register">
                  <Button>Załóż konto</Button>
                </NavLink>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>

      <footer className="border-t border-slate-200 py-6 text-center text-sm text-slate-400">
        TalentFlow — oceniamy działania, nie papierki.
      </footer>
    </div>
  );
}
