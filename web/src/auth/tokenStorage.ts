// Keeps the login tokens in the browser between visits.

export interface AuthTokens {
  accessToken: string;
  refreshToken: string;
  expiresAt: number; // epoch milliseconds
}

const KEY = "tadabbur.auth";

export const tokenStorage = {
  get(): AuthTokens | null {
    try {
      const raw = localStorage.getItem(KEY);
      return raw ? (JSON.parse(raw) as AuthTokens) : null;
    } catch {
      return null;
    }
  },
  set(tokens: AuthTokens): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(tokens));
    } catch {
      // storage unavailable (private mode); the session will just not survive a reload
    }
  },
  clear(): void {
    try {
      localStorage.removeItem(KEY);
    } catch {
      // ignore
    }
  },
};
