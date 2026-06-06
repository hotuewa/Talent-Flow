import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api, errorMessage } from "../../api/client";
import { useToast } from "../../lib/toast";
import type { ChallengeResponse, Paginated, SubmissionResponse } from "../../api/types";
import { Alert, Button, Card, Field, Input, PageLoader, Select, StatusBadge, Textarea } from "../../components/ui";

function ReviewForm({ submissionId, onDone }: { submissionId: string; onDone: () => void }) {
  const { push } = useToast();
  const [score, setScore] = useState(80);
  const [decision, setDecision] = useState("Shortlist");
  const [comment, setComment] = useState("");
  const [loading, setLoading] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await api.post(`/submissions/${submissionId}/reviews`, { score, decision, comment });
      push("Ocena zapisana.", "success");
      onDone();
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setLoading(false);
    }
  };

  return (
    <form onSubmit={submit} className="mt-4 grid gap-3 rounded-xl bg-slate-50 p-4 sm:grid-cols-[120px_160px_1fr_auto] sm:items-end">
      <Field label="Wynik (0–100)">
        <Input type="number" min={0} max={100} value={score} onChange={(e) => setScore(Number(e.target.value))} />
      </Field>
      <Field label="Decyzja">
        <Select value={decision} onChange={(e) => setDecision(e.target.value)}>
          <option value="Shortlist">Shortlist</option>
          <option value="Accept">Accept</option>
          <option value="Reject">Reject</option>
        </Select>
      </Field>
      <Field label="Komentarz (wewnętrzny)">
        <Textarea rows={1} value={comment} onChange={(e) => setComment(e.target.value)} />
      </Field>
      <Button type="submit" loading={loading}>
        Oceń
      </Button>
    </form>
  );
}

export default function ChallengeSubmissionsPage() {
  const { challengeId } = useParams<{ challengeId: string }>();
  const [challenge, setChallenge] = useState<ChallengeResponse | null>(null);
  const [subs, setSubs] = useState<SubmissionResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reviewing, setReviewing] = useState<string | null>(null);

  const load = () => {
    setLoading(true);
    Promise.all([
      api.get<ChallengeResponse>(`/challenges/${challengeId}`),
      api.get<Paginated<SubmissionResponse>>(`/challenges/${challengeId}/submissions?pageSize=100`),
    ])
      .then(([ch, s]) => {
        setChallenge(ch);
        setSubs(s.items);
      })
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  };

  useEffect(load, [challengeId]);

  if (loading) return <PageLoader />;
  if (error) return <Alert>{error}</Alert>;

  return (
    <div className="space-y-6">
      <Link to="/company/challenges" className="text-sm font-semibold text-indigo-600">
        ← Panel firmy
      </Link>
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Zgłoszenia</h1>
        <p className="text-sm text-slate-500">{challenge?.title}</p>
      </div>

      {subs.length === 0 ? (
        <Card className="text-center text-slate-500">Brak zgłoszeń do tego zadania.</Card>
      ) : (
        <div className="space-y-3">
          {subs.map((s) => (
            <Card key={s.id}>
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <div className="flex items-center gap-2">
                    <StatusBadge status={s.status} />
                    <span className="text-xs text-slate-400">
                      {new Date(s.submittedAt).toLocaleString("pl-PL")}
                    </span>
                  </div>
                  <a
                    href={s.solutionUrl}
                    target="_blank"
                    rel="noreferrer"
                    className="mt-1 inline-block break-all text-sm font-medium text-indigo-600 hover:underline"
                  >
                    {s.solutionUrl}
                  </a>
                  {s.notes && <p className="mt-1 text-sm text-slate-600">{s.notes}</p>}
                </div>
                <Button variant="secondary" onClick={() => setReviewing((r) => (r === s.id ? null : s.id))}>
                  {reviewing === s.id ? "Ukryj" : "Oceń"}
                </Button>
              </div>
              {reviewing === s.id && (
                <ReviewForm
                  submissionId={s.id}
                  onDone={() => {
                    setReviewing(null);
                    load();
                  }}
                />
              )}
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
