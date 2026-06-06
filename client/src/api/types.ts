export interface MeResponse {
  id: string;
  email: string;
  roles: string[];
  displayName: string;
  companyId?: string | null;
  companyRole?: string | null;
}

export interface LoginResponse {
  accessToken: string;
  accessTokenExpiresIn: number;
  tokenType: string;
  user: MeResponse;
}

export interface Paginated<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface SkillRef {
  skillId: string;
  name: string;
}

export interface ChallengeResponse {
  id: string;
  companyId: string;
  companyName: string;
  title: string;
  description: string;
  difficulty: string;
  status: string;
  publishedAt?: string | null;
  deadline?: string | null;
  skills: SkillRef[];
}

export interface SubmissionResponse {
  id: string;
  challengeId: string;
  challengeTitle: string;
  candidateUserId: string;
  solutionUrl: string;
  notes?: string | null;
  status: string;
  submittedAt: string;
}

export interface ReviewResponse {
  id: string;
  submissionId: string;
  reviewerUserId: string;
  score: number;
  comment?: string | null;
  decision: string;
  createdAt: string;
}

export interface CandidateSkill {
  skillId: string;
  name: string;
  level: string;
}

export interface CandidateProfileResponse {
  userId: string;
  headline?: string | null;
  bio?: string | null;
  locationCity?: string | null;
  yearsOfExperience: number;
  isOpenToWork: boolean;
  visibility: string;
  skills: CandidateSkill[];
}

export interface PlanResponse {
  plan: string;
  activeChallengeLimit: number;
}

export interface SubscriptionResponse {
  plan: string;
  status: string;
  currentPeriodEnd?: string | null;
}

export interface CompanyResponse {
  id: string;
  name: string;
  slug: string;
  description?: string | null;
  websiteUrl?: string | null;
}

export interface CompanyMember {
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
  joinedAt: string;
}

export interface ConsentInput {
  type: "Privacy" | "TermsOfService" | "Marketing";
  granted: boolean;
}

export interface ConsentState {
  type: string;
  granted: boolean;
  documentVersion: string;
  timestamp: string;
}

export interface InvitationResponse {
  id: string;
  email: string;
  role: string;
  expiresAt: string;
}

export interface CandidateListItem {
  userId: string;
  headline?: string | null;
  locationCity?: string | null;
  yearsOfExperience: number;
  isOpenToWork: boolean;
}

export interface SkillResponse {
  id: string;
  name: string;
  slug: string;
}
