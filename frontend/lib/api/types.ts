/**
 * Ballast API response envelope.
 * All responses have success, statusCode, messages (on error), data (on success).
 */

export interface ApiResult<T = unknown> {
  success: boolean
  statusCode: number
  messages?: string[]
  data?: T
}

export interface CursorPage<T> {
  items: T[]
  nextCursor: string | null
  hasNext: boolean
}

/** Data returned by POST /v1/ballast/auth/login (and /auth/refresh). */
export interface LoginResponseData {
  accessToken: string
  refreshToken: string
  tokenType: string
  userId: string
  email: string
  sessionId: string
  /**
   * Force-password-reset gate. True when `ApplicationUser.MustResetPassword` is
   * set on the backend. Also returned by /auth/refresh and surfaced via a 403
   * `password_reset_required` from any protected endpoint. The client mounts a
   * non-dismissible change-password modal until the flag clears.
   */
  requiresPasswordReset?: boolean
}

/** User DTO from GET/PUT /v1/ballast/users/{id}. Ballast has no avatar. */
export interface UserDto {
  id: string
  email: string
  userName: string | null
  phoneNumber: string | null
  /** All roles assigned to this user. Empty array = no roles. */
  roles: string[]
  isActive: boolean
  /** Identity lockout (failed logins); cannot sign in until unlocked/expired. */
  isLocked: boolean
  /** Admin suspended: sign-in blocked until resume-suspension. */
  isAdminSuspended: boolean
  /** Must reset password before sign-in. */
  mustResetPassword: boolean
  createdAtUtc: string
  updatedAtUtc: string | null
}

/** Payload for PUT /v1/ballast/users/{id} (profile update). `roles` applied only when caller is Admin. */
export interface UpdateUserPayload {
  userName?: string | null
  phoneNumber?: string | null
  /** Full set of roles to assign (replaces existing). Omit to leave unchanged. */
  roles?: string[]
  /** Admin-only. Force the target user to change their password on next login. */
  mustResetPassword?: boolean
}
