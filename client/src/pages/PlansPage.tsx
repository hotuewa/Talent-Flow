import { useEffect, useState } from "react";
import { api, errorMessage } from "../api/client";
import type { PlanResponse } from "../api/types";
import { Alert, Badge, Card, PageLoader } from "../components/ui";

export default function PlansPage() {
  const [plans, setPlans] = useState<PlanResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .get<PlanResponse[]>("/billing/plans")
      .then(setPlans)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <PageLoader />;

  return (
    <div className="space-y-6">
      <div className="text-center">
        <h1 className="text-3xl font-bold text-slate-900">Plany</h1>
        <p className="mt-1 text-slate-500">Wybierz plan dopasowany do skali rekrutacji.</p>
      </div>
      {error && <Alert>{error}</Alert>}
      <div className="grid gap-4 md:grid-cols-3">
        {plans.map((p, i) => (
          <Card key={p.plan} className={i === 1 ? "ring-2 ring-indigo-500" : ""}>
            <div className="flex items-center justify-between">
              <h3 className="text-lg font-bold text-slate-900">{p.plan}</h3>
              {i === 1 && <Badge color="indigo">Popularny</Badge>}
            </div>
            <p className="mt-4 text-3xl font-extrabold text-slate-900">
              {p.activeChallengeLimit >= 1000000 ? "∞" : p.activeChallengeLimit}
              <span className="ml-1 text-base font-medium text-slate-400">aktywnych zadań</span>
            </p>
            <p className="mt-2 text-sm text-slate-500">
              {p.plan === "Free" ? "Na start, bez opłat." : "Więcej miejsca na talenty."}
            </p>
          </Card>
        ))}
      </div>
      <p className="text-center text-xs text-slate-400">
        Płatności obsługuje Stripe (w wersji demo moduł jest wyłączony).
      </p>
    </div>
  );
}
