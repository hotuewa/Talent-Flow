import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api, errorMessage } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { useToast } from "../lib/toast";
import type { ChallengeResponse, SubmissionResponse } from "../api/types";
import { Alert, Badge, Button, Card, Field, Input, PageLoader, StatusBadge, Textarea } from "../components/ui";

export default function ChallengeDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { isCandidate, isCompany, user } = useAuth();
  const { push } = useToast();

  const [challenge, setChallenge] = useState<ChallengeResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [solutionUrl, setSolutionUrl] = useState("");
  const [notes, setNotes] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [submitted, setSubmitted] = useState<SubmissionResponse | null>(null);

  useEffect(() => {
    setLoading(true);
    api
      .get<ChallengeResponse>(`/challenges/${id}`)
      .then(setChallenge)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [id]);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      const res = await api.post<SubmissionResponse>(`/challenges/${id}/submissions`, { solutionUrl, notes });
      setSubmitted(res);
      push("Zgłoszenie wysłane!", "success");
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) return <PageLoader />;
  if (error || !challenge)
    return (
      <div className="mx-auto max-w-lg space-y-4">
        <Alert>{error ?? "Nie znaleziono zadania."}</Alert>
        <Link to="/challenges" className="text-sm font-semibold text-indigo-600">
          ← Wróć do zadań
        </Link>
      </div>
    );

  const isOwner = isCompany && user?.companyId === challenge.companyId;

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <Link to="/challenges" className="text-sm font-semibold text-indigo-600">
        ← Zadania
      </Link>

      <Card>
        <div className="flex flex-wrap items-center gap-2">
          <Badge color="indigo">{challenge.difficulty}</Badge>
          <StatusBadge status={challenge.status} />
        </div>
        <h1 className="mt-3 text-3xl font-bold text-slate-900">{challenge.title}</h1>
        <p className="mt-1 text-slate-500">{challenge.companyName}</p>

        <p className="mt-6 whitespace-pre-wrap text-slate-700">{challenge.description}</p>

        {challenge.skills.length > 0 && (
          <div className="mt-6">
            <h3 className="text-sm font-semibold text-slate-500">Wymagane umiejętności</h3>
            <div className="mt-2 flex flex-wrap gap-1.5">
              {challenge.skills.map((s) => (
                <Badge key={s.skillId}>{s.name}</Badge>
              ))}
            </div>
          </div>
        )}

        {challenge.deadline && (
          <p className="mt-6 text-sm text-slate-500">
            Termin: {new Date(challenge.deadline).toLocaleDateString("pl-PL")}
          </p>
        )}

        {isOwner && (
          <div className="mt-6">
            <Link to={`/company/challenges/${challenge.id}/submissions`}>
              <Button variant="secondary">Zobacz zgłoszenia</Button>
            </Link>
          </div>
        )}
      </Card>

      {isCandidate && challenge.status === "Published" && (
        <Card>
          <h2 className="text-xl font-bold text-slate-900">Zgłoś rozwiązanie</h2>
          {submitted ? (
            <div className="mt-4">
              <Alert type="success">
                Zgłoszenie wysłane — status: <strong>{submitted.status}</strong>. Śledź je w „Moje zgłoszenia".
              </Alert>
            </div>
          ) : (
            <form onSubmit={submit} className="mt-4 space-y-4">
              <Field label="Link do rozwiązania (repo / demo)">
                <Input
                  type="url"
                  placeholder="https://github.com/..."
                  value={solutionUrl}
                  onChange={(e) => setSolutionUrl(e.target.value)}
                  required
                />
              </Field>
              <Field label="Notatki (opcjonalnie)">
                <Textarea rows={3} value={notes} onChange={(e) => setNotes(e.target.value)} />
              </Field>
              <Button type="submit" loading={submitting}>
                Wyślij zgłoszenie
              </Button>
            </form>
          )}
        </Card>
      )}
    </div>
  );
}
