/**
 * Session cookie name (a flag the app reads to know "am I signed in?").
 * Set on login; cleared on logout. The real token lives in local/sessionStorage
 * (token-storage); this cookie is only a lightweight presence flag.
 */
export const SESSION_COOKIE_NAME = "ballast_session"

/** Access-token storage key (must match token-storage). */
export const BALLAST_ACCESS_TOKEN_KEY = "ballast_access_token"
