import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { ResetPasswordForm } from "./reset-password-form"

const push = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push }),
  useSearchParams: () => new URLSearchParams("email=reset%40me.co"),
}))

const resetPassword = vi.fn()
const forgotPassword = vi.fn()
vi.mock("@/lib/api/auth", () => ({
  resetPassword: (...a: unknown[]) => resetPassword(...a),
  forgotPassword: (...a: unknown[]) => forgotPassword(...a),
}))

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}))

describe("ResetPasswordForm", () => {
  beforeEach(() => vi.clearAllMocks())

  it("resets the password and redirects to /login", async () => {
    resetPassword.mockResolvedValueOnce({ success: true })
    render(<ResetPasswordForm />)
    await waitFor(() =>
      expect(screen.getByLabelText("Email")).toHaveValue("reset@me.co")
    )
    fireEvent.change(screen.getByLabelText("Reset code"), {
      target: { value: "code12" },
    })
    fireEvent.change(screen.getByLabelText("New password"), {
      target: { value: "Passw0rd!" },
    })
    fireEvent.change(screen.getByLabelText("Confirm password"), {
      target: { value: "Passw0rd!" },
    })
    fireEvent.click(screen.getByRole("button", { name: /reset password/i }))
    await waitFor(() =>
      expect(resetPassword).toHaveBeenCalledWith({
        email: "reset@me.co",
        code: "CODE12",
        newPassword: "Passw0rd!",
      })
    )
    await waitFor(() => expect(push).toHaveBeenCalledWith("/login"))
  })
})
