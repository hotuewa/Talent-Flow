import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { api, getToken, setToken } from "../api/client";
import type { LoginResponse, MeResponse } from "../api/types";

interface AuthContextValue {
  user: MeResponse | null;
  loading: boolean;
  isCandidate: boolean;
  isCompany: boolean;
  isAdmin: boolean;
  login: (email: string, password: string) => Promise<MeResponse>;
  logout: () => Promise<void>;
  refreshUser: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue>(null!);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<MeResponse | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    (async () => {
      if (getToken()) {
        try {
          setUser(await api.get<MeResponse>("/auth/me"));
        } catch {
          setToken(null);
        }
      }
      setLoading(false);
    })();
  }, []);

  const login = async (email: string, password: string) => {
    const res = await api.post<LoginResponse>("/auth/login", { email, password });
    setToken(res.accessToken);
    setUser(res.user);
    return res.user;
  };

  const logout = async () => {
    try {
      await api.post("/auth/logout");
    } catch {
      /* ignore */
    }
    setToken(null);
    setUser(null);
  };

  const refreshUser = async () => {
    try {
      setUser(await api.get<MeResponse>("/auth/me"));
    } catch {
      /* ignore */
    }
  };

  const value: AuthContextValue = {
    user,
    loading,
    isCandidate: user?.roles.includes("Candidate") ?? false,
    isCompany: user?.roles.includes("Company") ?? false,
    isAdmin: user?.roles.includes("Admin") ?? false,
    login,
    logout,
    refreshUser,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext);
