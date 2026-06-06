import { useEffect, useState } from "react";
import { api, errorMessage } from "../../api/client";
import { useToast } from "../../lib/toast";
import type { PlanResponse, SubscriptionResponse } from "../../api/types";
import { Alert, Badge, Button, Card, PageLoader } from "../../components/ui";

export default function BillingPage() {
  const { push } = useToast();
  const [sub, setSub] = useState<SubscriptionResponse | null>(null);
  const [plans, setPlans] = useState<PlanResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    Promise.all([
      api.get<SubscriptionResponse>("/billing/subscription"),
      api.get<PlanResponse[]>("/billing/plans"),
    ])
      .then(([s, p]) => { setSub(s); setPlans(p); })
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, []);

  const checkout = async (plan: string) => {
    try {
      const res = await api.post<{ url: string }>("/billing/checkout-session", {
        plan,
        successUrl: `${window.location.origin}/company/billing`,
        cancelUrl: `${window.location.origin}/company/billing`,
      });
      window.location.href = res.url;
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  if (loading) return <PageLoader />;

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Subskrypcja</h1>
      {error && <Alert>{error}</Alert>}

      {sub && (
        <Card className="flex items-center justify-between">
          <div>
            <p className="text-sm text-slate-500">Twój plan</p>
            <p className="text-2xl font-bold text-slate-900">{sub.plan}</p>
          </div>
          <Badge color={sub.status === "Active" ? "emerald" : "slate"}>{sub.status}</Badge>
        </Card>
      )}

      <div className="grid gap-4 md:grid-cols-3">
        {plans.map((p, i) => (
          <Card key={p.plan} className={i === 1 ? "ring-2 ring-indigo-500" : ""}>
            <h3 className="text-lg font-bold text-slate-900">{p.plan}</h3>
            <p className="mt-3 text-3xl font-extrabold text-slate-900">
              {p.activeChallengeLimit >= 1000000 ? "∞" : p.activeChallengeLimit}
              <span className="ml-1 text-sm font-medium text-slate-400">zadań</span>
            </p>
            {p.plan !== "Free" && (
              <Button variant="secondary" className="mt-4 w-full" onClick={() => checkout(p.plan)}>
                Wykup {p.plan}
              </Button>
            )}
          </Card>
        ))}
      </div>
      <p className="text-center text-xs text-slate-400">
        Płatności obsługuje Stripe. W wersji demo moduł jest wyłączony (zwróci 503).
      </p>
    </div>
  );
}
