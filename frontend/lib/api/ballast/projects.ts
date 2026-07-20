import {
  ballastDel,
  ballastGet,
  ballastPatch,
  ballastPost,
  ballastPut,
} from "@/lib/api/client"
import type { ApiResult, CursorPage } from "@/lib/api/types"
import { reportRequestError } from "@/lib/api/request-status/request-status"
import { readBallastApiResultJson } from "@/lib/api/ballast/parse-ballast-result"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"

export type BallastProjectItemDto = {
  id: string
  name: string
  description: string | null
  /** ISO date `YYYY-MM-DD`, or null if not set */
  expectedDate: string | null
  createdAtUtc: string
  isActive: boolean
  /** Highest artifact version id for this project; null if no versions */
  latestArtifactVersionId?: string | null
  /**
   * Pipeline status for that version (Genesis: Idle, Running, Completed, Failed, Paused).
   * Null when there are no artifact versions.
   */
  latestPipelineStatus?: string | null
}

export type CreateBallastProjectPayload = {
  name: string
  description: string | null
  expectedDate: string | null
  isActive: boolean
}

export type UpdateBallastProjectPayload = {
  name: string
  description: string | null
  expectedDate: string | null
  isActive: boolean
}

export type BallastProjectsCursorPage = CursorPage<BallastProjectItemDto>

/** GET /v1/ballast/projects — cursor-paginated, newest first. */
export async function getProjectsPage(params: {
  pageSize: number
  cursor: string | null
  searchText: string | null
  activeState?: ActiveState
}): Promise<BallastProjectsCursorPage> {
  const {
    pageSize,
    cursor,
    searchText,
    activeState = ActiveStateValue.Active,
  } = params

  const q = new URLSearchParams()
  q.set("pageSize", String(pageSize))
  if (cursor) q.set("cursor", cursor)
  if (searchText) q.set("searchText", searchText)
  q.set("activeState", activeState)

  const res = await ballastGet(`/v1/ballast/projects?${q.toString()}`)
  const json = await readBallastApiResultJson<BallastProjectsCursorPage>(res)

  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to fetch"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function getBallastProject(
  projectId: string
): Promise<BallastProjectItemDto> {
  const res = await ballastGet(`/v1/ballast/projects/${projectId}`)
  const json = await readBallastApiResultJson<BallastProjectItemDto>(res)

  if (res.status === 404 || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      (res.status === 404 ? "Not found" : `HTTP ${res.status}`) ||
      "Failed to fetch"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function createBallastProject(
  payload: CreateBallastProjectPayload
): Promise<BallastProjectItemDto> {
  const res = await ballastPost("/v1/ballast/projects", payload)
  const json = await readBallastApiResultJson<BallastProjectItemDto>(res)

  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to create"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function updateBallastProject(
  projectId: string,
  payload: UpdateBallastProjectPayload
): Promise<BallastProjectItemDto> {
  const res = await ballastPut(`/v1/ballast/projects/${projectId}`, payload)
  const json = await readBallastApiResultJson<BallastProjectItemDto>(res)

  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to update"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}

export async function deleteBallastProject(
  projectId: string
): Promise<ApiResult<boolean>> {
  const res = await ballastDel(`/v1/ballast/projects/${projectId}`)
  const json = await readBallastApiResultJson<boolean>(res)
  return json
}

export async function restoreBallastProject(
  projectId: string
): Promise<BallastProjectItemDto> {
  const res = await ballastPatch(`/v1/ballast/projects/${projectId}/restore`)
  const json = await readBallastApiResultJson<BallastProjectItemDto>(res)

  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to restore"
    reportRequestError(message)
    throw new Error(message)
  }

  return json.data
}
