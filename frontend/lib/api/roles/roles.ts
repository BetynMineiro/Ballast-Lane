import { ballastGet } from "@/lib/api/client"
import type { ApiResult, CursorPage } from "@/lib/api/types"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"
import { reportRequestError } from "@/lib/api/request-status/request-status"

export type RoleItemDto = { id: string; name: string; isActive: boolean }

export async function getRolesPage(params: {
  pageSize: number
  cursor: string | null
  searchText: string | null
  activeState?: ActiveState
}): Promise<CursorPage<RoleItemDto>> {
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

  const res = await ballastGet(`/v1/ballast/roles?${q.toString()}`)
  const json = (await res.json()) as ApiResult<CursorPage<RoleItemDto>>

  if (!res.ok || !json.success || !json.data) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to fetch"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function getRole(roleId: string): Promise<RoleItemDto> {
  const res = await ballastGet(`/v1/ballast/roles/${roleId}`)
  const json = (await res.json()) as ApiResult<RoleItemDto>

  if (res.status === 404 || !json.success || !json.data) {
    const message =
      json.messages?.join(", ") ||
      (res.status === 404 ? "Not found" : `HTTP ${res.status}`) ||
      "Failed to fetch"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}
