import { useEffect, useState } from "react";
import { api, errorMessage } from "../../api/client";
import { useToast } from "../../lib/toast";
import type { CandidateProfileResponse, CandidateSkill, SkillResponse } from "../../api/types";
import { Alert, Badge, Button, Card, Field, Input, PageLoader, Select, Textarea } from "../../components/ui";

const LEVELS = ["Beginner", "Intermediate", "Advanced"];

function SkillsEditor({ initial }: { initial: CandidateSkill[] }) {
  const { push } = useToast();
  const [skills, setSkills] = useState<CandidateSkill[]>(initial);
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<SkillResponse[]>([]);
  const [level, setLevel] = useState("Intermediate");
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (query.trim().length < 1) {
      setResults([]);
      return;
    }
    const t = setTimeout(() => {
      api.get<SkillResponse[]>(`/skills?search=${encodeURIComponent(query)}`).then(setResults).catch(() => {});
    }, 200);
    return () => clearTimeout(t);
  }, [query]);

  const add = (s: SkillResponse) => {
    if (skills.some((x) => x.skillId === s.id)) return;
    setSkills([...skills, { skillId: s.id, name: s.name, level }]);
    setQuery("");
    setResults([]);
  };

  const remove = (skillId: string) => setSkills(skills.filter((s) => s.skillId !== skillId));
  const setSkillLevel = (skillId: string, lvl: string) =>
    setSkills(skills.map((s) => (s.skillId === skillId ? { ...s, level: lvl } : s)));

  const save = async () => {
    setSaving(true);
    try {
      await api.put("/candidates/me/skills", {
        skills: skills.map((s) => ({ skillId: s.skillId, level: s.level })),
      });
      push("Umiejętności zapisane.", "success");
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <Card>
      <h2 className="text-lg font-bold text-slate-900">Umiejętności</h2>
      <p className="mt-1 text-sm text-slate-500">Dodaj technologie, w których jesteś dobry — firmy szukają po nich.</p>

      <div className="mt-4 grid gap-3 sm:grid-cols-[1fr_160px]">
        <div className="relative">
          <Field label="Szukaj umiejętności">
            <Input value={query} onChange={(e) => setQuery(e.target.value)} placeholder="np. React, C#, SQL" />
          </Field>
          {results.length > 0 && (
            <div className="absolute z-10 mt-1 w-full overflow-hidden rounded-lg border border-slate-200 bg-white shadow-lg">
              {results.map((s) => (
                <button
                  key={s.id}
                  type="button"
                  onClick={() => add(s)}
                  className="block w-full px-3 py-2 text-left text-sm hover:bg-indigo-50"
                >
                  {s.name}
                </button>
              ))}
            </div>
          )}
        </div>
        <Field label="Poziom dla nowych">
          <Select value={level} onChange={(e) => setLevel(e.target.value)}>
            {LEVELS.map((l) => (
              <option key={l} value={l}>{l}</option>
            ))}
          </Select>
        </Field>
      </div>

      <div className="mt-4 space-y-2">
        {skills.length === 0 && <p className="text-sm text-slate-400">Brak umiejętności — dodaj pierwszą powyżej.</p>}
        {skills.map((s) => (
          <div key={s.skillId} className="flex items-center justify-between rounded-lg bg-slate-50 px-3 py-2">
            <Badge color="indigo">{s.name}</Badge>
            <div className="flex items-center gap-2">
              <Select value={s.level} onChange={(e) => setSkillLevel(s.skillId, e.target.value)} className="h-8 py-0 text-xs">
                {LEVELS.map((l) => (
                  <option key={l} value={l}>{l}</option>
                ))}
              </Select>
              <button type="button" onClick={() => remove(s.skillId)} className="text-rose-500 hover:text-rose-700">
                ✕
              </button>
            </div>
          </div>
        ))}
      </div>

      <Button className="mt-4" onClick={save} loading={saving}>Zapisz umiejętności</Button>
    </Card>
  );
}

export default function CandidateProfilePage() {
  const { push } = useToast();
  const [profile, setProfile] = useState<CandidateProfileResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .get<CandidateProfileResponse>("/candidates/me")
      .then(setProfile)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, []);

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!profile) return;
    setSaving(true);
    try {
      const updated = await api.put<CandidateProfileResponse>("/candidates/me", {
        headline: profile.headline,
        bio: profile.bio,
        locationCity: profile.locationCity,
        yearsOfExperience: profile.yearsOfExperience,
        isOpenToWork: profile.isOpenToWork,
        visibility: profile.visibility,
      });
      setProfile(updated);
      push("Profil zapisany.", "success");
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <PageLoader />;
  if (error || !profile) return <Alert>{error ?? "Brak profilu."}</Alert>;

  const patch = (p: Partial<CandidateProfileResponse>) => setProfile({ ...profile, ...p });

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Mój profil</h1>

      <Card>
        <form onSubmit={save} className="space-y-4">
          <Field label="Nagłówek (np. Senior .NET Developer)">
            <Input value={profile.headline ?? ""} onChange={(e) => patch({ headline: e.target.value })} maxLength={200} />
          </Field>
          <Field label="O mnie">
            <Textarea rows={4} value={profile.bio ?? ""} onChange={(e) => patch({ bio: e.target.value })} maxLength={5000} />
          </Field>
          <div className="grid grid-cols-2 gap-4">
            <Field label="Miasto">
              <Input value={profile.locationCity ?? ""} onChange={(e) => patch({ locationCity: e.target.value })} />
            </Field>
            <Field label="Lata doświadczenia">
              <Input
                type="number"
                min={0}
                max={70}
                value={profile.yearsOfExperience}
                onChange={(e) => patch({ yearsOfExperience: Number(e.target.value) })}
              />
            </Field>
          </div>
          <div className="grid grid-cols-2 items-end gap-4">
            <Field label="Widoczność">
              <Select value={profile.visibility} onChange={(e) => patch({ visibility: e.target.value })}>
                <option value="Public">Publiczny</option>
                <option value="Private">Prywatny</option>
              </Select>
            </Field>
            <label className="flex items-center gap-2 pb-2 text-sm font-medium text-slate-700">
              <input
                type="checkbox"
                checked={profile.isOpenToWork}
                onChange={(e) => patch({ isOpenToWork: e.target.checked })}
              />
              Otwarty na pracę
            </label>
          </div>

          <Button type="submit" loading={saving}>
            Zapisz profil
          </Button>
        </form>
      </Card>

      <SkillsEditor initial={profile.skills} />
    </div>
  );
}
