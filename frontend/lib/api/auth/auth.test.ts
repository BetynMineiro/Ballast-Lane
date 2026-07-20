import { describe, expect, it, vi, beforeEach } from "vitest"
import {
  confirmEmail,
  forgotPassword,
  login,
  register,
  resendConfirmation,
  resetPassword,
} from "./auth"
import { ballastGet, ballastPost } from "@/lib/api/client"

vi.mock("@/lib/api/client", () => ({
  ballastGet: vi.fn(),
  ballastPost: vi.fn(),
}))

vi.mock("@/lib/auth/token-storage", () => ({
  setTokens: vi.fn(),
  clearTokens: vi.fn(),
  getSessionId: vi.fn(() => null),
}))

vi.mock("@/lib/api/account/password-reset-state", () => ({
  setRequiresPasswordReset: vi.fn(),
}))

import { setTokens } from "@/lib/auth/token-storage"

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

describe("auth api", () => {
  const post = vi.mocked(ballastPost)
  const get = vi.mocked(ballastGet)

  beforeEach(() => {
    vi.clearAllMocks()
  })

  it("login posts credentials and stores tokens on success", async () => {
    post.mockResolvedValueOnce(
      jsonRes({
        success: true,
        statusCode: 200,
        data: {
          accessToken: "a.b.c",
          sessionId: "sid-1",
          userId: "u1",
          email: "x@y.z",
        },
      })
    )
    const result = await login({ email: "x@y.z", password: "pw" })
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith(
      "/v1/ballast/auth/login",
      { email: "x@y.z", password: "pw" },
      expect.objectContaining({ skipAuth: true, credentials: "include" })
    )
    expect(setTokens).toHaveBeenCalledWith("a.b.c", "sid-1", true)
  })

  it("login does not store tokens on failure", async () => {
    post.mockResolvedValueOnce(
      jsonRes(
        { success: false, statusCode: 401, messages: ["bad"] },
        { ok: false, status: 401 }
      )
    )
    const result = await login({ email: "x@y.z", password: "pw" })
    expect(result.success).toBe(false)
    expect(setTokens).not.toHaveBeenCalled()
  })

  it("register posts to /register", async () => {
    post.mockResolvedValueOnce(jsonRes({ success: true, statusCode: 200 }))
    const result = await register({
      email: " a@b.co ",
      userName: " user ",
      password: "pw",
    })
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith(
      "/v1/ballast/auth/register",
      { email: "a@b.co", userName: "user", password: "pw" },
      { skipAuth: true }
    )
  })

  it("confirmEmail posts email + code", async () => {
    post.mockResolvedValueOnce(jsonRes({}, { ok: true, status: 204 }))
    const result = await confirmEmail({ email: "a@b.co", code: "ABC123" })
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith(
      "/v1/ballast/auth/confirm-email",
      { email: "a@b.co", code: "ABC123" },
      { skipAuth: true }
    )
  })

  it("resendConfirmation posts email", async () => {
    post.mockResolvedValueOnce(jsonRes({}, { ok: true, status: 204 }))
    const result = await resendConfirmation("a@b.co")
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith(
      "/v1/ballast/auth/resend-confirmation",
      { email: "a@b.co" },
      { skipAuth: true }
    )
  })

  it("forgotPassword returns success on ok", async () => {
    post.mockResolvedValueOnce(jsonRes({}, { ok: true, status: 200 }))
    const result = await forgotPassword("a@b.co")
    expect(result.success).toBe(true)
    expect(post).toHaveBeenCalledWith(
      "/v1/ballast/auth/forgot-password",
      { email: "a@b.co" },
      { skipAuth: true }
    )
  })

  it("resetPassword returns messages on failure", async () => {
    post.mockResolvedValueOnce(
      jsonRes(
        { success: false, statusCode: 400, messages: ["expired"] },
        { ok: false, status: 400 }
      )
    )
    const result = await resetPassword({
      email: "a@b.co",
      code: "CODE",
      newPassword: "pw",
    })
    expect(result.success).toBe(false)
    expect(result.messages).toEqual(["expired"])
    expect(get).not.toHaveBeenCalled()
  })
})
