import { describe, expect, it, vi, beforeEach } from "vitest"
import {
  listBallastProjectInputs,
  uploadBallastProjectInputs,
  deleteBallastProjectInput,
  getBallastProjectInputDownloadUrl,
} from "./project-inputs"
import { ballastTestJsonResponse } from "@/lib/api/ballast/test-json-response"
import { ballastDel, ballastGet, ballastPost } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
  ballastDel: vi.fn(),
}))

vi.mock("@/lib/api/request-status/request-status", () => ({
  reportRequestError: vi.fn(),
}))

describe("project-inputs", () => {
  const ballastGetMock = vi.mocked(ballastGet)
  const ballastPostMock = vi.mocked(ballastPost)
  const ballastDelMock = vi.mocked(ballastDel)

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it("listBallastProjectInputs returns data on success", async () => {
    const doc = {
      id: "019d0000-0000-7000-8000-000000000001",
      originalFileName: "a.txt",
      contentType: "text/plain",
      sizeBytes: 3,
      uploadedAtUtc: "2026-01-01T00:00:00Z",
    }
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: [doc] })
    )

    const pid = "019d0000-0000-7000-8000-000000000002"
    const result = await listBallastProjectInputs(pid)

    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${pid}/inputs`
    )
    expect(result).toEqual([doc])
  })

  it("listBallastProjectInputs throws when success false", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse(
        { success: false, messages: ["nope"] },
        { ok: false, status: 400 }
      )
    )

    await expect(
      listBallastProjectInputs("019d0000-0000-7000-8000-000000000002")
    ).rejects.toThrow()
  })

  it("uploadBallastProjectInputs posts FormData with files field", async () => {
    const upload = {
      results: [
        {
          fileName: "x.txt",
          success: true,
          errorMessage: null,
          document: {
            id: "019d0000-0000-7000-8000-000000000099",
            originalFileName: "x.txt",
            contentType: "text/plain",
            sizeBytes: 2,
            uploadedAtUtc: "2026-01-01T00:00:00Z",
          },
        },
      ],
    }
    ballastPostMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true, data: upload })
    )

    const pid = "019d0000-0000-7000-8000-000000000003"
    const file = new File([new Uint8Array([1, 2])], "x.txt", {
      type: "text/plain",
    })
    const result = await uploadBallastProjectInputs(pid, [file])

    expect(ballastPostMock).toHaveBeenCalledTimes(1)
    const [, body] = ballastPostMock.mock.calls[0]
    expect(body).toBeInstanceOf(FormData)
    expect(result).toEqual(upload)
  })

  it("deleteBallastProjectInput calls delete endpoint", async () => {
    ballastDelMock.mockResolvedValueOnce(
      ballastTestJsonResponse({ success: true })
    )

    const pid = "019d0000-0000-7000-8000-000000000004"
    const did = "019d0000-0000-7000-8000-000000000005"
    await deleteBallastProjectInput(pid, did)

    expect(ballastDelMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${pid}/inputs/${did}`
    )
  })

  it("getBallastProjectInputDownloadUrl returns url", async () => {
    ballastGetMock.mockResolvedValueOnce(
      ballastTestJsonResponse({
        success: true,
        data: { downloadUrl: "https://signed.example/o" },
      })
    )

    const pid = "019d0000-0000-7000-8000-000000000006"
    const did = "019d0000-0000-7000-8000-000000000007"
    const url = await getBallastProjectInputDownloadUrl(pid, did)

    expect(ballastGetMock).toHaveBeenCalledWith(
      `/v1/ballast/projects/${pid}/inputs/${did}/download`
    )
    expect(url).toBe("https://signed.example/o")
  })
})
