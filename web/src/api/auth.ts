import type { CurrentUser } from "../types/auth";
import { ApiError, apiGet, apiPost, type TokenResponse } from "./client";

export const authApi = {
  register: async (email: string, password: string) => {
    try {
      await apiPost<void>("/api/auth/register", { email, password }, false);
    } catch (err) {
      // Identity reports a used email as "Username '...' is already taken."
      if (err instanceof ApiError && err.status === 400 && /already taken/i.test(err.message)) {
        throw new ApiError(400, "An account with this email already exists. Try logging in.");
      }
      throw err;
    }
  },

  login: async (email: string, password: string) => {
    try {
      return await apiPost<TokenResponse>("/api/auth/login", { email, password }, false);
    } catch (err) {
      // ASP.NET Identity answers a wrong password with 401 "Failed"; show something clearer.
      if (err instanceof ApiError && err.status === 401) {
        throw new ApiError(401, "Incorrect email or password.");
      }
      throw err;
    }
  },

  /** Signs in to the shared demo account so judges can try the app without signing up. */
  demo: () => apiPost<TokenResponse>("/api/auth/demo", undefined, false),

  me: (signal?: AbortSignal) => apiGet<CurrentUser>("/api/auth/me", signal),
};
