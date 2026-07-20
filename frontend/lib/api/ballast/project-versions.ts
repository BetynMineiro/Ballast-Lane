import { ballastGet, ballastPost } from "@/lib/api/client"
import type { CursorPage } from "@/lib/api/types"
import { reportRequestError } from "@/lib/api/request-status/request-status"
import { readBallastApiResultJson } from "@/lib/api/ballast/parse-ballast-result"

export type BallastArtifactVersionItemDto = {
  id: string
  pipelineProjectId: string
  versionNumber: number
  parentVersionId: string | null
  changeSummary: string | null
  pipelineStatus: string
  currentStepIndex: number
  totalSteps: number
  createdAtUtc: string
}

export async function listBallastProjectArtifactVersions(params: {
  projectId: string
  pageSize?: number
  cursor?: string | null
}): Promise<CursorPage<BallastArtifactVersionItemDto>> {
  const { projectId, pageSize = 20, cursor = null } = params
  const q = new URLSearchParams()
  q.set("pageSize", String(pageSize))
  if (cursor) q.set("cursor", cursor)

  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions?${q.toString()}`
  )
  const json =
    await readBallastApiResultJson<CursorPage<BallastArtifactVersionItemDto>>(
      res
    )
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to list artifact versions"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export type CreateBallastArtifactVersionPayload = {
  parentVersionId?: string | null
  changeSummary?: string | null
}

/** POST /v1/ballast/projects/{projectId}/versions — creates a new artifact version (e.g. when the project has inputs but no version yet). */
export async function createBallastArtifactVersion(
  projectId: string,
  payload: CreateBallastArtifactVersionPayload = {}
): Promise<BallastArtifactVersionItemDto> {
  const body = {
    parentVersionId: payload.parentVersionId ?? null,
    changeSummary: payload.changeSummary ?? null,
  }
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/versions`,
    body
  )
  const json =
    await readBallastApiResultJson<BallastArtifactVersionItemDto>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to create artifact version"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}
