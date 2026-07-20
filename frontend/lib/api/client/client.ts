/**
 * HTTP client for the Ballast API (with authentication).
 * - Base URL from NEXT_PUBLIC_BALLAST_API_URL.
 * - Adds Authorization: Bearer <accessToken> for authenticated requests.
 * - On 401: single-flight refresh against the Ballast API, retry once; if that
 *   fails, clears tokens and redirects to /login.
 * - On 403: `password_reset_required` sets the force-reset flag; anything else
 *   redirects to /forbidden.
 *
 * Use from Client Components only (token storage is client-side).
 */

import {
  clearTokens,
  getAccessToken,
  setTokens,
} from "@/lib/auth/token-storage"
import { getBallastBaseUrl } from "@/lib/core/config"
import { isClient } from "@/lib/core/env"
import {
  clearRequestError,
  reportRequestError,
  requestFinished,
  requestStarted,
} from "@/lib/api/request-status/request-status"
import { setRequiresPasswordReset } from "@/lib/api/account/password-reset-state"

/** Backend code returned in a 403 envelope when the user must reset their password. */
const PASSWORD_RESET_REQUIRED_ERROR = "password_reset_required"

export interface RequestOptions extends Omit<RequestInit, "body"> {
  /** Skip adding the Bearer token (use for login, refresh, register). */
  skipAuth?: boolean
  /** When true, 401/403 do not clear the session or redirect. */
  suppressAuthRedirects?: boolean
  /** Request body (object will be JSON.stringify'd) */
  body?: unknown
}

/**
 * The refresh token is one-time-use on the backend. When the access token
 * expires, multiple concurrent requests can race to refresh — the first
 * consumes the token and the rest fail. Deduplicate (single-flight).
 */
let refreshInFlight: Promise<boolean> | null = null

function buildUrl(base: string, path: string): string {
  const b = base.trim().replace(/\/$/, "")
  const normalizedPath = path.startsWith("/") ? path : `/${path}`
  return b ? `${b}${normalizedPath}` : normalizedPath
}

function serializeBody(body: unknown): BodyInit | undefined {
  if (body === undefined || body === null) return undefined
  if (typeof body === "string") return body
  if (body instanceof FormData) return body
  return JSON.stringify(body)
}

function redirectToLogin(): void {
  if (!isClient()) return
  const pathname = globalThis.window.location.pathname
  if (pathname.includes("/login")) return
  globalThis.window.location.href = "/login"
}

function redirectToForbidden(): void {
  if (!isClient()) return
  const pathname = globalThis.window.location.pathname
  if (pathname.includes("/forbidden")) return
  globalThis.window.location.href = "/forbidden"
}

async function requestWithBase(
  getBase: () => string,
  path: string,
  options: RequestOptions = {}
): Promise<Response> {
  requestStarted()
  const {
    skipAuth = false,
    suppressAuthRedirects = false,
    body,
    headers = {},
    ...rest
  } = options
  const url = buildUrl(getBase(), path)

  const doFetch = (token: string | null): Promise<Response> => {
    const h: Record<string, string> = {
      ...(headers as Record<string, string>),
    }
    if (!(body instanceof FormData)) h["Content-Type"] = "application/json"
    if (!skipAuth && token && token.trim().includes(".")) {
      h.Authorization = `Bearer ${token.trim()}`
    }
    return fetch(url, {
      ...rest,
      headers: h,
      body: serializeBody(body),
    })
  }

  try {
    clearRequestError()
    const accessToken = skipAuth ? null : getAccessToken()
    let res = await doFetch(accessToken)

    if (res.status === 401 && !skipAuth) {
      const refreshed = await tryRefreshSingleFlight()
      if (refreshed) {
        res = await doFetch(getAccessToken())
      }
      if (res.status === 401 && !suppressAuthRedirects) {
        clearTokens()
        redirectToLogin()
      }
    }

    if (res.status === 403) {
      const errorCode = await peekForbiddenErrorCode(res)
      if (errorCode === PASSWORD_RESET_REQUIRED_ERROR) {
        setRequiresPasswordReset(true)
      } else if (!suppressAuthRedirects) {
        redirectToForbidden()
      }
    }

    return res
  } catch (e) {
    reportRequestError(e)
    throw e
  } finally {
    requestFinished()
  }
}

/**
 * Inspects a 403 body for the well-known `error` code. Reads from a clone so
 * the original Response stays consumable by the caller.
 */
async function peekForbiddenErrorCode(res: Response): Promise<string | null> {
  try {
    const clone = res.clone()
    const json = (await clone.json()) as {
      error?: string
      code?: string
      data?: { error?: string }
    } | null
    return json?.error ?? json?.code ?? json?.data?.error ?? null
  } catch {
    return null
  }
}

async function tryRefreshSingleFlight(): Promise<boolean> {
  if (refreshInFlight) return await refreshInFlight
  refreshInFlight = tryRefresh().finally(() => {
    refreshInFlight = null
  })
  return await refreshInFlight
}

async function tryRefresh(): Promise<boolean> {
  const url = `${getBallastBaseUrl()}/v1/ballast/auth/refresh`
  let res: Response
  try {
    res = await fetch(url, {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({}),
    })
  } catch {
    return false
  }
  if (!res.ok) return false
  const json = await res.json().catch(() => null)
  const data = json?.data
  if (data?.accessToken) {
    setTokens(data.accessToken, data.sessionId)
    if (typeof data.requiresPasswordReset === "boolean") {
      setRequiresPasswordReset(data.requiresPasswordReset)
    }
    return true
  }
  return false
}

/** GET (Ballast API) */
export function ballastGet(
  path: string,
  options: RequestOptions = {}
): Promise<Response> {
  return requestWithBase(getBallastBaseUrl, path, { ...options, method: "GET" })
}

/** POST (Ballast API) */
export function ballastPost(
  path: string,
  body?: unknown,
  options: RequestOptions = {}
): Promise<Response> {
  return requestWithBase(getBallastBaseUrl, path, {
    ...options,
    method: "POST",
    body,
  })
}

/** PUT (Ballast API) */
export function ballastPut(
  path: string,
  body?: unknown,
  options: RequestOptions = {}
): Promise<Response> {
  return requestWithBase(getBallastBaseUrl, path, {
    ...options,
    method: "PUT",
    body,
  })
}

/** PATCH (Ballast API) */
export function ballastPatch(
  path: string,
  body?: unknown,
  options: RequestOptions = {}
): Promise<Response> {
  return requestWithBase(getBallastBaseUrl, path, {
    ...options,
    method: "PATCH",
    body,
  })
}

/** DELETE (Ballast API) */
export function ballastDel(
  path: string,
  options: RequestOptions = {}
): Promise<Response> {
  return requestWithBase(getBallastBaseUrl, path, {
    ...options,
    method: "DELETE",
  })
}
