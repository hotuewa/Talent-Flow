import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api, errorMessage } from "../../api/client";
import type { SubmissionResponse } from "../../api/types";
import { Alert, Card, PageLoader, StatusBadge } from "../../components/ui";

export default function MySubmissionsPage() {
  const [items, setItems] = useState<SubmissionResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .get<SubmissionResponse[]>("/candidates/me/submissions")
      .then(setItems)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <PageLoader />;

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Moje zgłoszenia</h1>
      {error && <Alert>{error}</Alert>}
      {items.length === 0 ? (
        <Card className="text-center text-slate-500">
          Nie masz jeszcze zgłoszeń.{" "}
          <Link to="/challenges" className="font-semibold text-indigo-600">
            Przeglądaj zadania
          </Link>
        </Card>
      ) : (
        <div className="space-y-3">
          {items.map((s) => (
            <Card key={s.id} className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h3 className="font-semibold text-slate-900">{s.challengeTitle}</h3>
                <a
                  href={s.solutionUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="break-all text-sm text-indigo-600 hover:underline"
                >
                  {s.solutionUrl}
                </a>
                <p className="mt-1 text-xs text-slate-400">
                  Wysłano: {new Date(s.submittedAt).toLocaleString("pl-PL")}
                </p>
              </div>
              <StatusBadge status={s.status} />
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
