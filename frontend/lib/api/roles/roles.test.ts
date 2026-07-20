import { describe, expect, it, vi, beforeEach } from "vitest"
import { getRole, getRolesPage } from "./roles"
import { ballastGet } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
}))

vi.mock("@/lib/api/request-status/request-status", () => ({
  reportRequestError: vi.fn(),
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

describe("roles api", () => {
  const get = vi.mocked(ballastGet)

  beforeEach(() => vi.clearAllMocks())

  it("getRolesPage returns page", async () => {
    const page = {
      items: [{ id: "r1", name: "Admin", isActive: true }],
      nextCursor: null,
      hasNext: false,
    }
    get.mockResolvedValueOnce(
      jsonRes({ success: true, statusCode: 200, data: page })
    )
    const result = await getRolesPage({
      pageSize: 10,
      cursor: null,
      searchText: null,
    })
    expect(result).toEqual(page)
    expect(get.mock.calls[0][0]).toContain("/v1/ballast/roles?")
  })

  it("getRole throws on 404 envelope", async () => {
    get.mockResolvedValueOnce(
      jsonRes(
        { success: false, statusCode: 404, messages: ["gone"] },
        { ok: false, status: 404 }
      )
    )
    await expect(getRole("r1")).rejects.toThrow()
  })
})
