/**
 * Auth API helpers (login, register, confirm email, forgot/reset password,
 * logout). Use from Client Components.
 * All endpoints under /v1/ballast/auth/...
 */

import { clearTokens, getSessionId, setTokens } from "@/lib/auth/token-storage"
import type { ApiResult, LoginResponseData } from "@/lib/api/types"
import { ballastPost } from "@/lib/api/client"
import { getBallastBaseUrl } from "@/lib/core/config"
import { setRequiresPasswordReset } from "@/lib/api/account/password-reset-state"

const CONTACT_API_ERROR =
  "Could not reach the API. Check NEXT_PUBLIC_BALLAST_API_URL."

export interface LoginCredentials {
  email: string
  password: string
  /** When false, tokens are stored in sessionStorage only. Default true. */
  rememberMe?: boolean
}

/** POST /v1/ballast/auth/login. On success, stores tokens and sessionId. */
export async function login(
  credentials: LoginCredentials
): Promise<ApiResult<LoginResponseData>> {
  const res = await ballastPost("/v1/ballast/auth/login", credentials, {
    skipAuth: true,
    credentials: "include",
  })
  let json: ApiResult<LoginResponseData>
  try {
    json = (await res.json()) as ApiResult<LoginResponseData>
  } catch {
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }

  if (res.ok && json.success && json.data?.accessToken) {
    const rememberMe = credentials.rememberMe ?? true
    setTokens(json.data.accessToken, json.data.sessionId, rememberMe)
    setRequiresPasswordReset(json.data.requiresPasswordReset === true)
  }

  return json
}

export interface RegisterPayload {
  email: string
  userName: string
  password: string
}

/** POST /v1/ballast/auth/register — client self-registration (assigned Client role). */
export async function register(
  payload: RegisterPayload
): Promise<ApiResult<unknown>> {
  const res = await ballastPost(
    "/v1/ballast/auth/register",
    {
      email: payload.email.trim(),
      userName: payload.userName.trim(),
      password: payload.password,
    },
    { skipAuth: true }
  )
  if (res.status === 204) return { success: true, statusCode: 204 }
  let json: ApiResult<unknown>
  try {
    json = (await res.json()) as ApiResult<unknown>
  } catch {
    if (res.ok) return { success: true, statusCode: res.status }
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }
  return json
}

export interface ConfirmEmailPayload {
  email: string
  code: string
}

/** POST /v1/ballast/auth/confirm-email. */
export async function confirmEmail(
  payload: ConfirmEmailPayload
): Promise<ApiResult<unknown>> {
  const res = await ballastPost(
    "/v1/ballast/auth/confirm-email",
    { email: payload.email.trim(), code: payload.code.trim() },
    { skipAuth: true }
  )
  if (res.ok) return { success: true, statusCode: res.status }
  let json: ApiResult<unknown>
  try {
    json = (await res.json()) as ApiResult<unknown>
  } catch {
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }
  return json
}

/** POST /v1/ballast/auth/resend-confirmation. */
export async function resendConfirmation(
  email: string
): Promise<ApiResult<unknown>> {
  const res = await ballastPost(
    "/v1/ballast/auth/resend-confirmation",
    { email: email.trim() },
    { skipAuth: true }
  )
  if (res.ok) return { success: true, statusCode: res.status }
  let json: ApiResult<unknown>
  try {
    json = (await res.json()) as ApiResult<unknown>
  } catch {
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }
  return json
}

/** POST /v1/ballast/auth/forgot-password. */
export async function forgotPassword(
  email: string
): Promise<ApiResult<unknown>> {
  const res = await ballastPost(
    "/v1/ballast/auth/forgot-password",
    { email: email.trim() },
    { skipAuth: true }
  )
  if (res.ok) return { success: true, statusCode: 200 }
  let json: ApiResult<unknown>
  try {
    json = (await res.json()) as ApiResult<unknown>
  } catch {
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }
  return json
}

export interface ResetPasswordPayload {
  email: string
  code: string
  newPassword: string
}

/** POST /v1/ballast/auth/reset-password. */
export async function resetPassword(
  payload: ResetPasswordPayload
): Promise<ApiResult<unknown>> {
  const res = await ballastPost(
    "/v1/ballast/auth/reset-password",
    {
      email: payload.email.trim(),
      code: payload.code.trim(),
      newPassword: payload.newPassword,
    },
    { skipAuth: true }
  )
  if (res.ok) return { success: true, statusCode: 200 }
  let json: ApiResult<unknown>
  try {
    json = (await res.json()) as ApiResult<unknown>
  } catch {
    return {
      success: false,
      statusCode: res.status || 500,
      messages: [CONTACT_API_ERROR],
    }
  }
  return json
}

/**
 * Revokes the current session on the server (if any), then clears tokens.
 * Call before redirecting to login (e.g. from user menu).
 */
export async function logout(): Promise<void> {
  const baseUrl = getBallastBaseUrl()
  const sessionId = getSessionId()
  if (baseUrl && sessionId) {
    try {
      await ballastPost("/v1/ballast/auth/logout", { sessionId })
    } catch {
      // Ignore revoke errors; clear local state anyway.
    }
  }
  clearTokens()
}
