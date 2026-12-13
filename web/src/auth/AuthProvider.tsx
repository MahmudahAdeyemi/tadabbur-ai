import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { authApi } from "../api/auth";
import { clearLastRead } from "../api/reader";
import { setSessionExpiredHandler, toStoredTokens, type TokenResponse } from "../api/client";
import type { CurrentUser } from "../types/auth";
import { AuthContext, type AuthContextValue } from "./AuthContext";
import { tokenStorage } from "./tokenStorage";

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [isLoading, setIsLoading] = useState(() => tokenStorage.get() !== null);

  const logout = useCallback(() => {
    tokenStorage.clear();
    clearLastRead(); // the next person on this browser shouldn't see where you were reading
    setUser(null);
  }, []);

  // If a refresh fails anywhere in the app, sign the user out.
  useEffect(() => {
    setSessionExpiredHandler(() => setUser(null));
    return () => setSessionExpiredHandler(null);
  }, []);

  // On first load, restore a saved session.
  useEffect(() => {
    if (!tokenStorage.get()) return;
    const controller = new AbortController();
    authApi
      .me(controller.signal)
      .then(setUser)
      .catch(() => {
        if (!controller.signal.aborted) tokenStorage.clear();
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsLoading(false);
      });
    return () => controller.abort();
  }, []);

  const startSession = useCallback(async (tokens: TokenResponse) => {
    tokenStorage.set(toStoredTokens(tokens));
    setUser(await authApi.me());
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isLoading,
      login: async (email, password) => startSession(await authApi.login(email, password)),
      register: async (email, password) => {
        await authApi.register(email, password);
        await startSession(await authApi.login(email, password));
      },
      loginAsDemo: async () => startSession(await authApi.demo()),
      logout,
    }),
    [user, isLoading, startSession, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
