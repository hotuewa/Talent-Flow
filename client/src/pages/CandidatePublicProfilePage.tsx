import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { api, errorMessage } from "../api/client";
import type { CandidateProfileResponse } from "../api/types";
import { Alert, Badge, Card, PageLoader } from "../components/ui";

export default function CandidatePublicProfilePage() {
  const { userId } = useParams<{ userId: string }>();
  const [profile, setProfile] = useState<CandidateProfileResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api
      .get<CandidateProfileResponse>(`/candidates/${userId}`)
      .then(setProfile)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [userId]);

  if (loading) return <PageLoader />;
  if (error || !profile) return <Alert>{error ?? "Profil niedostępny."}</Alert>;

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <Card>
        <div className="flex items-center gap-4">
          <span className="grid h-16 w-16 place-items-center rounded-full bg-gradient-to-br from-indigo-500 to-violet-600 text-2xl font-bold text-white">
            {(profile.headline ?? "K").charAt(0).toUpperCase()}
          </span>
          <div>
            <h1 className="text-2xl font-bold text-slate-900">{profile.headline ?? "Kandydat"}</h1>
            <p className="text-sm text-slate-500">
              {profile.locationCity ?? "—"} · {profile.yearsOfExperience} lat doświadczenia
            </p>
          </div>
          {profile.isOpenToWork && <Badge color="emerald">Open to work</Badge>}
        </div>

        {profile.bio && <p className="mt-6 whitespace-pre-wrap text-slate-700">{profile.bio}</p>}

        {profile.skills.length > 0 && (
          <div className="mt-6">
            <h3 className="text-sm font-semibold text-slate-500">Umiejętności</h3>
            <div className="mt-2 flex flex-wrap gap-1.5">
              {profile.skills.map((s) => (
                <Badge key={s.skillId} color="indigo">{s.name} · {s.level}</Badge>
              ))}
            </div>
          </div>
        )}
      </Card>
    </div>
  );
}
