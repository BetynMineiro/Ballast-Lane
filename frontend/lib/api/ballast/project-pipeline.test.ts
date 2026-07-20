import { describe, expect, it, vi, beforeEach } from "vitest"
import {
  continueBallastPipeline,
  getBallastPipelineArtifact,
  getBallastPipelineRunStatus,
  getBallastPipelineVersionFileText,
  listBallastPipelineArtifacts,
  listBallastPipelineVersionFiles,
  retryBallastPipelineStep,
  rewindBallastPipelineToStep,
  runBallastPipeline,
  uploadBallastPipelineVersionInput,
} from "./project-pipeline"
import { ballastTestJsonResponse } from "@/lib/api/ballast/test-json-response"
import { ballastGet, ballastPost } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
}))

vi.mock("@/lib/api/request-status/request-status", () => ({
  reportRequestError: vi.fn(),
}))

describe("project-pipeline", () => {
  const ballastGetMock = vi.mocked(ballastGet)
  const ballastPostMock = vi.mocked(ballastPost)
  const projectId = "019d0000-0000-7000-8000-000000000001"
  const versionId = "019d0000-0000-7000-8000-000000000002"

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it("getBallastPipelineRunStatus returns data on success", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Running",
      currentStepIndex: 2,
      totalSteps: 10,
      steps: [{ stepId: "file", status: "completed" }],
      error: null,
      startedAtUtc: "2026-01-01T00:00:00Z",
      completedAtUtc: null,
    }
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )

    const result = await getBallastPipelineRunStatus(projectId, versionId)
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/status`
    )
    expect(result).toEqual(dto)
  })

  it("getBallastPipelineArtifact encodes artifact type in path", async () => {
    const art = {
      artifactType: "market-analysis",
      contentJson: "{}",
      createdByAgent: "agent",
      createdAtUtc: "2026-01-01T00:00:00Z",
    }
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: art })
    )

    await getBallastPipelineArtifact(projectId, versionId, "market-analysis")
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/artifacts/market-analysis`
    )
  })

  it("listBallastPipelineVersionFiles returns data on success", async () => {
    const files = [
      {
        id: "019d0000-0000-7000-8000-000000000003",
        fileType: "documentation",
        storageObjectPath: "x",
        originalFileName: "doc.md",
        downloadUrl: "https://example.com/signed",
        createdAtUtc: "2026-01-01T00:00:00Z",
      },
    ]
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: files })
    )

    const result = await listBallastPipelineVersionFiles(projectId, versionId)
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/files`
    )
    expect(result).toEqual(files)
  })

  it("getBallastPipelineRunStatus throws when success false", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse(
        { success: false, messages: ["nope"] },
        { ok: false }
      )
    )
    await expect(
      getBallastPipelineRunStatus(projectId, versionId)
    ).rejects.toThrow()
  })

  it("runBallastPipeline posts interactiveSteps", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Running",
      currentStepIndex: 0,
      totalSteps: 10,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    const result = await runBallastPipeline(projectId, versionId, {
      interactiveSteps: true,
    })
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/run`,
      { interactiveSteps: true }
    )
    expect(result).toEqual(dto)
  })

  it("continueBallastPipeline posts to pipeline/continue", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Paused",
      currentStepIndex: 3,
      totalSteps: 10,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    const result = await continueBallastPipeline(projectId, versionId)
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/continue`
    )
    expect(result).toEqual(dto)
  })

  it("runBallastPipeline sends empty object when body is null", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Running",
      currentStepIndex: 0,
      totalSteps: 10,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    await runBallastPipeline(projectId, versionId, null)
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/run`,
      {}
    )
  })

  it("retryBallastPipelineStep posts stepIndex", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Running",
      currentStepIndex: 2,
      totalSteps: 10,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    const result = await retryBallastPipelineStep(projectId, versionId, 2)
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/steps/retry`,
      { stepIndex: 2 }
    )
    expect(result).toEqual(dto)
  })

  it("rewindBallastPipelineToStep posts targetStepIndex", async () => {
    const dto = {
      versionId,
      pipelineStatus: "Idle",
      currentStepIndex: 1,
      totalSteps: 10,
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    const result = await rewindBallastPipelineToStep(projectId, versionId, 3)
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/steps/rewind`,
      { targetStepIndex: 3 }
    )
    expect(result).toEqual(dto)
  })

  it("uploadBallastPipelineVersionInput posts FormData with versionId query", async () => {
    const file = new File(["x"], "in.txt", { type: "text/plain" })
    const dto = {
      id: "019d0000-0000-7000-8000-000000000099",
      fileType: "input",
      storageObjectPath: "p",
      originalFileName: "in.txt",
      downloadUrl: null,
      createdAtUtc: "2026-01-01T00:00:00Z",
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: dto })
    )
    const result = await uploadBallastPipelineVersionInput(
      projectId,
      versionId,
      file
    )
    expect(ballastPostMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/upload?versionId=${encodeURIComponent(versionId)}`,
      expect.any(FormData)
    )
    expect(result).toEqual(dto)
  })

  it("continueBallastPipeline throws when envelope success is false", async () => {
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse(
        { success: false, messages: ["bad"] },
        { ok: false, status: 400 }
      )
    )
    await expect(
      continueBallastPipeline(projectId, versionId)
    ).rejects.toThrow()
  })

  it("listBallastPipelineArtifacts returns list", async () => {
    const list = [
      {
        artifactType: "chunks",
        contentJson: "{}",
        createdByAgent: "file-agent",
        createdAtUtc: "2026-01-01T00:00:00Z",
      },
    ]
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: list })
    )
    const result = await listBallastPipelineArtifacts(projectId, versionId)
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/artifacts`
    )
    expect(result).toEqual(list)
  })

  it("getBallastPipelineVersionFileText returns text from Result envelope", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({
        success: true,
        data: { text: "# Doc\n" },
      })
    )
    const fileId = "019d0000-0000-7000-8000-0000000000aa"
    const result = await getBallastPipelineVersionFileText(
      projectId,
      versionId,
      fileId
    )
    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${projectId}/versions/${versionId}/files/${encodeURIComponent(fileId)}/content`
    )
    expect(result).toBe("# Doc\n")
  })
})
