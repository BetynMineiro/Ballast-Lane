/**
 * Session presence cookie. Client-side only (document.cookie).
 * When tokens live in sessionStorage (no "remember me"), the cookie is
 * session-only (no max-age).
 */

import { BALLAST_ACCESS_TOKEN_KEY, SESSION_COOKIE_NAME } from "./constants"

const COOKIE_MAX_AGE_DAYS = 7

function isClient(): boolean {
  return typeof document !== "undefined"
}

/** Sets the session cookie (call after login or when tokens exist in storage). */
export function setSessionCookie(): void {
  if (!isClient()) return
  const sessionOnly =
    typeof sessionStorage !== "undefined" &&
    sessionStorage.getItem(BALLAST_ACCESS_TOKEN_KEY) != null
  if (sessionOnly) {
    document.cookie = `${SESSION_COOKIE_NAME}=1; path=/; SameSite=Lax`
    return
  }
  const maxAge = COOKIE_MAX_AGE_DAYS * 24 * 60 * 60
  document.cookie = `${SESSION_COOKIE_NAME}=1; path=/; max-age=${maxAge}; SameSite=Lax`
}

/** Removes the session cookie (call on logout or when clearing tokens). */
export function clearSessionCookie(): void {
  if (!isClient()) return
  document.cookie = `${SESSION_COOKIE_NAME}=; path=/; max-age=0`
}
