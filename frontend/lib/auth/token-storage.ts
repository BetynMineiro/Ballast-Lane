/**
 * Token storage for Ballast API auth (access token + session id).
 * With "remember me": localStorage + long-lived session cookie.
 * Without: sessionStorage + session cookie (cleared when the browser session ends).
 * Only call from client code. clearTokens() wipes both storages and the cookie.
 *
 * The refresh token is never stored here — it lives in the backend-set HttpOnly
 * cookie, so "am I signed in?" reduces to "do I have an access token?".
 */

import { isClient } from "@/lib/core/env"
import { BALLAST_ACCESS_TOKEN_KEY } from "./constants"
import { clearSessionCookie, setSessionCookie } from "./session-cookie"

const ACCESS_KEY = BALLAST_ACCESS_TOKEN_KEY
const SESSION_ID_KEY = "ballast_session_id"

const ALL_KEYS = [ACCESS_KEY, SESSION_ID_KEY] as const

function readKey(key: string): string | null {
  if (!isClient()) return null
  const fromSession = sessionStorage.getItem(key)
  if (fromSession != null && fromSession !== "") return fromSession
  return localStorage.getItem(key)
}

function clearBothStorages(): void {
  if (!isClient()) return
  for (const key of ALL_KEYS) {
    sessionStorage.removeItem(key)
    localStorage.removeItem(key)
  }
}

function resolveWriteStorage(rememberMe?: boolean): Storage {
  if (!isClient()) return localStorage
  if (rememberMe === true) return localStorage
  if (rememberMe === false) return sessionStorage
  // Token refresh: keep the same layer as the current access token.
  if (sessionStorage.getItem(ACCESS_KEY) != null) return sessionStorage
  return localStorage
}

export function getAccessToken(): string | null {
  return readKey(ACCESS_KEY)
}

export function getSessionId(): string | null {
  return readKey(SESSION_ID_KEY)
}

export function setTokens(
  accessToken: string,
  sessionId?: string | null,
  rememberMe?: boolean
): void {
  if (!isClient()) return
  const store = resolveWriteStorage(rememberMe)
  clearBothStorages()
  store.setItem(ACCESS_KEY, accessToken)
  if (sessionId != null && sessionId !== "") {
    store.setItem(SESSION_ID_KEY, sessionId)
  } else {
    store.removeItem(SESSION_ID_KEY)
  }
  setSessionCookie()
}

export function clearTokens(): void {
  if (!isClient()) return
  clearBothStorages()
  clearSessionCookie()
}

export function hasTokens(): boolean {
  return !!getAccessToken()
}

type JwtPayload = {
  sub?: string
  email?: string
  name?: string
  full_name?: string
  given_name?: string
  family_name?: string
  roles?: string[] | string
}

function decodeToken(): JwtPayload | null {
  const token = getAccessToken()
  if (!token?.includes(".")) return null
  try {
    const [, payloadBase64] = token.split(".")
    const payloadJson = atob(
      payloadBase64.replaceAll("-", "+").replaceAll("_", "/")
    )
    return JSON.parse(payloadJson) as JwtPayload
  } catch {
    return null
  }
}

/** Decode JWT and return sub claim (user id). Only call from client. */
export function getUserIdFromToken(): string | null {
  const payload = decodeToken()
  return typeof payload?.sub === "string" ? payload.sub : null
}

/** Roles claim from the JWT (RoleClaimType = "roles"). Only call from client. */
export function getRolesFromToken(): string[] {
  const payload = decodeToken()
  const raw = payload?.roles
  if (Array.isArray(raw)) return raw
  if (typeof raw === "string" && raw !== "") return [raw]
  return []
}

/** Email and name from JWT for avatar fallback (Gravatar / initials). */
export function getEmailAndNameFromToken(): {
  email: string | null
  name: string | null
} {
  const payload = decodeToken()
  if (!payload) return { email: null, name: null }
  const email =
    payload.email ??
    (typeof payload.sub === "string" && payload.sub.includes("@")
      ? payload.sub
      : null)
  const name =
    payload.name ??
    payload.full_name ??
    (payload.given_name || payload.family_name
      ? [payload.given_name, payload.family_name]
          .filter(Boolean)
          .join(" ")
          .trim()
      : null)
  return { email, name }
}
