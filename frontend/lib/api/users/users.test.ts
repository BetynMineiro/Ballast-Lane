import { describe, expect, it, vi, beforeEach } from "vitest"
import { createUser, deleteUser, getUsersPage } from "./users"
import { ballastDel, ballastGet, ballastPost } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
  ballastDel: vi.fn(),
  ballastPatch: vi.fn(),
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

describe("users api", () => {
  const get = vi.mocked(ballastGet)
  const post = vi.mocked(ballastPost)
  const del = vi.mocked(ballastDel)

  beforeEach(() => vi.clearAllMocks())

  it("getUsersPage builds query and returns page", async () => {
    const page = { items: [], nextCursor: null, hasNext: false }
    get.mockResolvedValueOnce(
      jsonRes({ success: true, statusCode: 200, data: page })
    )
    const result = await getUsersPage({
      pageSize: 10,
      cursor: null,
      searchText: "bob",
      activeState: "Active",
    })
    expect(result).toEqual(page)
    expect(get).toHaveBeenCalledWith(
      expect.stringContaining("/v1/ballast/users?")
    )
    expect(get.mock.calls[0][0]).toContain("searchText=bob")
  })

  it("createUser posts trimmed body", async () => {
    post.mockResolvedValueOnce(
      jsonRes({ success: true, statusCode: 201, data: { id: "u1" } })
    )
    const result = await createUser({
      email: " a@b.co ",
      userName: " user ",
      password: "pw",
      roles: ["Client"],
    })
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith("/v1/ballast/users", {
      email: "a@b.co",
      userName: "user",
      password: "pw",
      roles: ["Client"],
    })
  })

  it("deleteUser returns success on 204", async () => {
    del.mockResolvedValueOnce(jsonRes({}, { ok: true, status: 204 }))
    const result = await deleteUser("u1")
    expect(result.success).toBe(true)
    expect(del).toHaveBeenCalledWith("/v1/ballast/users/u1")
  })
})
