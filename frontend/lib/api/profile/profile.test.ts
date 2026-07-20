import { describe, expect, it, vi, beforeEach } from "vitest"
import { changePassword, getCurrentUser, updateMe } from "./profile"
import { ballastGet, ballastPatch, ballastPut } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPut: vi.fn(),
  ballastPatch: vi.fn(),
}))

function jsonRes(
  body: unknown,
  init: { ok?: boolean; status?: number } = {}
): Response {
  return {
    ok: init.ok ?? true,
    status: init.status ?? 200,
    json: () => Promise.resolve(body),
  } as Response
}

describe("profile api", () => {
  const get = vi.mocked(ballastGet)
  const put = vi.mocked(ballastPut)
  const patch = vi.mocked(ballastPatch)

  beforeEach(() => vi.clearAllMocks())

  it("getCurrentUser calls /users/me", async () => {
    get.mockResolvedValueOnce(
      jsonRes({ success: true, statusCode: 200, data: { id: "u1" } })
    )
    const result = await getCurrentUser()
    expect(result.success).toBe(true)
    expect(get).toHaveBeenCalledWith("/v1/ballast/users/me")
  })

  it("updateMe PUTs /users/me", async () => {
    put.mockResolvedValueOnce(
      jsonRes({ success: true, statusCode: 200, data: { id: "u1" } })
    )
    const result = await updateMe({ userName: "n" })
    expect(result.success).toBe(true)
    expect(put).toHaveBeenCalledWith("/v1/ballast/users/me", { userName: "n" })
  })

  it("changePassword returns success on 204", async () => {
    patch.mockResolvedValueOnce(jsonRes({}, { ok: true, status: 204 }))
    const result = await changePassword("u1", { newPassword: "pw" })
    expect(result.success).toBe(true)
    expect(patch).toHaveBeenCalledWith("/v1/ballast/users/u1/password", {
      newPassword: "pw",
    })
  })

  it("changePassword surfaces messages on failure", async () => {
    patch.mockResolvedValueOnce(
      jsonRes(
        { success: false, statusCode: 400, messages: ["weak"] },
        { ok: false, status: 400 }
      )
    )
    const result = await changePassword("u1", { newPassword: "pw" })
    expect(result.success).toBe(false)
    expect(result.messages).toEqual(["weak"])
  })
})
