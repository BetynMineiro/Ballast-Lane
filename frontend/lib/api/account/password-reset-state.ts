/**
 * Module-level pub/sub for the "user must change their password" flag.
 *
 * Set from:
 *   - the login response (`requiresPasswordReset`)
 *   - the refresh response (same flag)
 *   - any authenticated request that comes back 403 with
 *     `password_reset_required` (detected centrally in `lib/api/client`)
 *
 * Cleared after `changePassword()` succeeds — the backend flips
 * `ApplicationUser.MustResetPassword` to false. Intentionally not persisted: it
 * is a server-truth flag re-read on every refresh.
 */

let requiresReset = false
const listeners = new Set<() => void>()

function notify(): void {
  for (const l of listeners) l()
}

export function getRequiresPasswordReset(): boolean {
  return requiresReset
}

export function setRequiresPasswordReset(value: boolean): void {
  if (requiresReset === value) return
  requiresReset = value
  notify()
}

export function subscribePasswordReset(listener: () => void): () => void {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}
