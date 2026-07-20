/**
 * Profile API (current-user read, profile update, change password).
 * Use from Client Components. Endpoints under /v1/ballast/users/...
 * Ballast has no avatar upload — the avatar is a read-only Gravatar.
 */

import type { ApiResult, UpdateUserPayload, UserDto } from "@/lib/api/types"
import { ballastGet, ballastPatch, ballastPut } from "@/lib/api/client"

export type UpdateUserResult = ApiResult<UserDto>

/** GET /v1/ballast/users/me. */
export async function getCurrentUser(): Promise<ApiResult<UserDto>> {
  const res = await ballastGet("/v1/ballast/users/me")
  const json = (await res.json()) as ApiResult<UserDto>
  if (res.ok) return json
  return {
    success: false,
    statusCode: json.statusCode ?? res.status,
    messages: json.messages ?? ["Failed to load profile."],
  }
}

/** PUT /v1/ballast/users/me — sends userName and phoneNumber. */
export async function updateMe(
  payload: UpdateUserPayload
): Promise<UpdateUserResult> {
  const res = await ballastPut("/v1/ballast/users/me", payload)
  const json = (await res.json()) as UpdateUserResult
  if (res.ok) return json
  return {
    success: false,
    statusCode: json.statusCode ?? res.status,
    messages: json.messages ?? ["Update failed."],
  }
}

/** PUT /v1/ballast/users/{id} — self or Admin. Prefer updateMe() for current user. */
export async function updateUser(
  userId: string,
  payload: UpdateUserPayload
): Promise<UpdateUserResult> {
  const res = await ballastPut(`/v1/ballast/users/${userId}`, payload)
  const json = (await res.json()) as UpdateUserResult
  if (res.ok) return json
  return {
    success: false,
    statusCode: json.statusCode ?? res.status,
    messages: json.messages ?? ["Update failed."],
  }
}

export interface ChangePasswordPayload {
  /** Omitted by admin paths and the force-password-reset flow. */
  currentPassword?: string
  newPassword: string
}

/** PATCH /v1/ballast/users/{id}/password. Returns success on 204. */
export async function changePassword(
  userId: string,
  payload: ChangePasswordPayload
): Promise<ApiResult<undefined>> {
  const res = await ballastPatch(
    `/v1/ballast/users/${userId}/password`,
    payload
  )
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  const json = (await res.json()) as ApiResult<object>
  return {
    success: false,
    statusCode: json.statusCode ?? res.status,
    messages: json.messages ?? ["Failed to change password."],
  }
}
