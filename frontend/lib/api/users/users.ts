import {
  ballastDel,
  ballastGet,
  ballastPatch,
  ballastPost,
} from "@/lib/api/client"
import type { ApiResult, CursorPage, UserDto } from "@/lib/api/types"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"
import { reportRequestError } from "@/lib/api/request-status/request-status"

export type UsersCursorPage = CursorPage<UserDto>

export type CreateUserPayload = {
  email: string
  userName: string
  password: string
  phoneNumber?: string | null
  roles?: string[]
}

export async function getUsersPage(params: {
  pageSize: number
  cursor: string | null
  searchText: string | null
  activeState?: ActiveState
}): Promise<UsersCursorPage> {
  const {
    pageSize,
    cursor,
    searchText,
    activeState = ActiveStateValue.All,
  } = params

  const q = new URLSearchParams()
  q.set("pageSize", String(pageSize))
  if (cursor) q.set("cursor", cursor)
  if (searchText) q.set("searchText", searchText)
  q.set("activeState", activeState)

  const res = await ballastGet(`/v1/ballast/users?${q.toString()}`)
  const json = (await res.json()) as ApiResult<UsersCursorPage>

  if (!res.ok || !json.success || !json.data) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to fetch"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

/** GET /v1/ballast/users/{id} (Admin). */
export async function getUser(userId: string): Promise<UserDto> {
  const res = await ballastGet(`/v1/ballast/users/${userId}`)
  const json = (await res.json()) as ApiResult<UserDto>

  if (res.status === 404 || !json.success || !json.data) {
    const message =
      json.messages?.join(", ") ||
      (res.status === 404 ? "Not found" : `HTTP ${res.status}`) ||
      "Failed to fetch user"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function createUser(
  payload: CreateUserPayload
): Promise<ApiResult<UserDto>> {
  const body: {
    email: string
    userName: string
    password: string
    phoneNumber?: string
    roles?: string[]
  } = {
    email: payload.email.trim(),
    userName: payload.userName.trim(),
    password: payload.password,
  }
  const phone = payload.phoneNumber?.trim()
  if (phone) body.phoneNumber = phone
  if (payload.roles && payload.roles.length > 0)
    body.roles = payload.roles.map((r) => r.trim()).filter(Boolean)

  const res = await ballastPost(`/v1/ballast/users`, body)
  let json: ApiResult<UserDto> | null = null
  try {
    json = (await res.json()) as ApiResult<UserDto>
  } catch {
    // no json body
  }

  if (res.ok && json?.success && json.data) {
    return json
  }

  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to create user."],
  }
}

/** Soft-delete user (deactivate). PATCH-free; DELETE → 204. */
export async function deleteUser(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastDel(`/v1/ballast/users/${userId}`)
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // some responses may not have a JSON body
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to deactivate user."],
  }
}

/** PATCH /v1/ballast/users/{id}/restore (Admin) → 204. */
export async function restoreUser(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastPatch(`/v1/ballast/users/${userId}/restore`)
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // no body
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to restore user."],
  }
}

/** PATCH /v1/ballast/users/{id}/unlock (Admin) → 204. */
export async function unlockUser(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastPatch(`/v1/ballast/users/${userId}/unlock`)
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // no body
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to unlock user."],
  }
}

/** PATCH /v1/ballast/users/{id}/suspend → 204. */
export async function suspendUser(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastPatch(`/v1/ballast/users/${userId}/suspend`)
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // ignore
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to suspend user."],
  }
}

/** PATCH /v1/ballast/users/{id}/resume-suspension → 204. */
export async function resumeSuspension(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastPatch(
    `/v1/ballast/users/${userId}/resume-suspension`
  )
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // ignore
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to resume user."],
  }
}

/** POST /v1/ballast/users/{id}/send-password-reset (Admin) → 204. */
export async function sendPasswordReset(
  userId: string
): Promise<ApiResult<undefined>> {
  const res = await ballastPost(
    `/v1/ballast/users/${userId}/send-password-reset`,
    {}
  )
  if (res.status === 204) {
    return { success: true, statusCode: 204, data: undefined }
  }
  let json: ApiResult<object> | null = null
  try {
    json = (await res.json()) as ApiResult<object>
  } catch {
    // ignore
  }
  return {
    success: false,
    statusCode: json?.statusCode ?? res.status,
    messages: json?.messages ?? ["Failed to send password reset."],
  }
}
