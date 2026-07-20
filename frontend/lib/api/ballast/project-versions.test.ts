import { describe, expect, it, vi, beforeEach } from "vitest"
import {
  createBallastArtifactVersion,
  listBallastProjectArtifactVersions,
} from "./project-versions"
import { ballastTestJsonResponse } from "@/lib/api/ballast/test-json-response"
import { ballastGet, ballastPost } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
}))

vi.mock("@/lib/api/request-status/request-status", () => ({
  reportRequestError: vi.fn(),
}))

describe("project-versions", () => {
  const ballastGetMock = vi.mocked(ballastGet)
  const ballastPostMock = vi.mocked(ballastPost)

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it("listBallastProjectArtifactVersions uses pageSize and cursor in query", async () => {
    const page = {
      items: [],
      nextCursor: null,
      hasNext: false,
    }
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: page })
    )

    const projectId = "019d0000-0000-7000-8000-000000000001"
    await listBallastProjectArtifactVersions({
      projectId,
      pageSize: 1,
      cursor: "42",
    })

    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions?pageSize=1&cursor=42`
    )
  })

  it("listBallastProjectArtifactVersions throws when success false", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse(
        { success: false, messages: ["missing"] },
        { ok: false, status: 404 }
      )
    )

    await expect(
      listBallastProjectArtifactVersions({
        projectId: "019d0000-0000-7000-8000-000000000002",
      })
    ).rejects.toThrow()
  })

  it("createBallastArtifactVersion posts JSON body", async () => {
    const dto = {
      id: "019d0000-0000-7000-8000-000000000099",
      pipelineProjectId: "019d0000-0000-7000-8000-000000000001",
      versionNumber: 1,
      parentVersionId: null,
      changeSummary: null,
      pipelineStatus: "idle",
      currentStepIndex: 0,
      totalSteps: 6,
      createdAtUtc: "2026-01-01T00:00:00Z",
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )

    const projectId = "019d0000-0000-7000-8000-000000000001"
    await createBallastArtifactVersion(projectId, {})
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions`,
      { parentVersionId: null, changeSummary: null }
    )
  })
})
