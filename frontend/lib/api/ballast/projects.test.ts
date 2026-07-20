import { describe, expect, it, vi, beforeEach } from "vitest"
import {
  createBallastProject,
  deleteBallastProject,
  getBallastProject,
  getProjectsPage,
  restoreBallastProject,
  updateBallastProject,
} from "./projects"
import { ballastTestJsonResponse } from "@/lib/api/ballast/test-json-response"
import {
  ballastDel,
  ballastGet,
  ballastPatch,
  ballastPost,
  ballastPut,
} from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
  ballastPut: vi.fn(),
  ballastDel: vi.fn(),
  ballastPatch: vi.fn(),
}))

vi.mock("@/lib/api/request-status/request-status", () => ({
  reportRequestError: vi.fn(),
}))

describe("projects", () => {
  const ballastGetMock = vi.mocked(ballastGet)
  const ballastPostMock = vi.mocked(ballastPost)
  const ballastPutMock = vi.mocked(ballastPut)
  const ballastDelMock = vi.mocked(ballastDel)
  const ballastPatchMock = vi.mocked(ballastPatch)
  const projectId = "019d0000-0000-7000-8000-000000000001"

  const sampleProject = {
    id: projectId,
    name: "P",
    description: null,
    expectedDate: null,
    createdAtUtc: "2026-01-01T00:00:00Z",
    isActive: true,
  }

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it("getProjectsPage builds cursor query and returns the page", async () => {
    const page = {
      items: [sampleProject],
      nextCursor: null,
      hasNext: false,
    }
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: page })
    )

    const result = await getProjectsPage({
      pageSize: 10,
      cursor: null,
      searchText: "x",
      activeState: "All",
    })
    expect(ballastGetMock).toHaveBeenCalledWith(
      expect.stringMatching(
        /\/v1\/ballast\/projects\?pageSize=10&searchText=x&activeState=All/
      )
    )
    expect(result).toEqual(page)
  })

  it("getBallastProject returns data on success", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: sampleProject })
    )
    await expect(getBallastProject(projectId)).resolves.toEqual(sampleProject)
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}`
    )
  })

  it("getBallastProject throws on 404 envelope", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse(
        { success: false, messages: ["gone"] },
        { ok: false, status: 404 }
      )
    )
    await expect(getBallastProject(projectId)).rejects.toThrow()
  })

  it("createBallastProject posts payload", async () => {
    const payload = {
      name: "N",
      description: "d",
      expectedDate: "2026-02-01",
      isActive: true,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: sampleProject })
    )
    await expect(createBallastProject(payload)).resolves.toEqual(sampleProject)
    expect(ballastPostMock).toHaveBeenCalledWith(
      "/v1/ballast/projects",
      payload
    )
  })

  it("updateBallastProject puts payload", async () => {
    const payload = {
      name: "N2",
      description: null,
      expectedDate: null,
      isActive: false,
    }
    ballastPutMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: sampleProject })
    )
    await expect(updateBallastProject(projectId, payload)).resolves.toEqual(
      sampleProject
    )
    expect(ballastPutMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}`,
      payload
    )
  })

  it("deleteBallastProject returns ApiResult from client", async () => {
    const apiResult = { success: true, data: true }
    ballastDelMock.mockResolvedValueOnce(ballastTestJsonResponse(apiResult))
    await expect(deleteBallastProject(projectId)).resolves.toEqual(apiResult)
    expect(ballastDelMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}`
    )
  })

  it("restoreBallastProject patches restore", async () => {
    ballastPatchMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: sampleProject })
    )
    await expect(restoreBallastProject(projectId)).resolves.toEqual(
      sampleProject
    )
    expect(ballastPatchMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/restore`
    )
  })
})
