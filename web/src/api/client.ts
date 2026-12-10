// One place that knows how to talk to our .NET API.
// Adds the login token to every request and refreshes it once if it has expired.

import { tokenStorage, type AuthTokens } from "../auth/tokenStorage";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5247";

/** Error thrown when the API answers with an error (400, 401, 404, 502...). */
export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

/** Shape returned by /api/auth/login, /api/auth/demo and /api/auth/refresh. */
export interface TokenResponse {
  tokenType: string;
  accessToken: string;
  expiresIn: number; // seconds
  refreshToken: string;
}

interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Called when the session can no longer be refreshed (set by AuthProvider). */
let onSessionExpired: (() => void) | null = null;
export function setSessionExpiredHandler(handler: (() => void) | null) {
  onSessionExpired = handler;
}

export function toStoredTokens(t: TokenResponse): AuthTokens {
  return {
    accessToken: t.accessToken,
    refreshToken: t.refreshToken,
    expiresAt: Date.now() + t.expiresIn * 1000,
  };
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "DELETE";
  body?: unknown;
  signal?: AbortSignal;
  auth?: boolean; // send the login token (default true)
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { auth = true } = options;
  let response = await send(path, options, auth ? tokenStorage.get()?.accessToken : undefined);

  // Access token expired: try one refresh, then repeat the request.
  if (response.status === 401 && auth && tokenStorage.get()) {
    const refreshed = await tryRefresh();
    if (refreshed) {
      response = await send(path, options, refreshed.accessToken);
    } else {
      tokenStorage.clear();
      onSessionExpired?.();
    }
  }

  if (!response.ok) throw await toApiError(response);

  if (response.status === 204) return undefined as T;
  const text = await response.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

export const apiGet = <T>(path: string, signal?: AbortSignal) => apiRequest<T>(path, { signal });
export const apiPost = <T>(path: string, body?: unknown, auth = true) =>
  apiRequest<T>(path, { method: "POST", body, auth });

async function send(path: string, options: RequestOptions, accessToken?: string): Promise<Response> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (options.body !== undefined) headers["Content-Type"] = "application/json";
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  try {
    return await fetch(`${API_BASE_URL}${path}`, {
      method: options.method ?? "GET",
      headers,
      body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
      signal: options.signal,
    });
  } catch (err) {
    if (err instanceof DOMException && err.name === "AbortError") throw err;
    throw new ApiError(0, "Can't reach the server. Is the API running?");
  }
}

let refreshInFlight: Promise<AuthTokens | null> | null = null;

async function tryRefresh(): Promise<AuthTokens | null> {
  // If several requests fail at once, they share one refresh call.
  refreshInFlight ??= (async () => {
    const current = tokenStorage.get();
    if (!current) return null;
    try {
      const res = await send("/api/auth/refresh", { method: "POST", body: { refreshToken: current.refreshToken } });
      if (!res.ok) return null;
      const tokens = toStoredTokens((await res.json()) as TokenResponse);
      tokenStorage.set(tokens);
      return tokens;
    } catch {
      return null;
    }
  })();

  try {
    return await refreshInFlight;
  } finally {
    refreshInFlight = null;
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  let message = `Request failed (${response.status})`;
  try {
    const problem = (await response.json()) as ProblemDetails;
    const firstValidationError = problem.errors ? Object.values(problem.errors).flat()[0] : undefined;
    message = firstValidationError ?? problem.detail ?? problem.title ?? message;
  } catch {
    // body was not JSON; keep the default message
  }
  return new ApiError(response.status, message);
}
