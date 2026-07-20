import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { ForgotPasswordForm } from "./forgot-password-form"

const push = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push }),
}))

const forgotPassword = vi.fn()
vi.mock("@/lib/api/auth", () => ({
  forgotPassword: (...a: unknown[]) => forgotPassword(...a),
}))

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}))

describe("ForgotPasswordForm", () => {
  beforeEach(() => vi.clearAllMocks())

  it("disables submit until the email looks valid", () => {
    render(<ForgotPasswordForm />)
    const button = screen.getByRole("button", { name: /send reset code/i })
    expect(button).toBeDisabled()
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "a@b.co" },
    })
    expect(button).not.toBeDisabled()
  })

  it("sends the code and redirects to reset-password", async () => {
    forgotPassword.mockResolvedValueOnce({ success: true })
    render(<ForgotPasswordForm />)
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "a@b.co" },
    })
    fireEvent.click(screen.getByRole("button", { name: /send reset code/i }))
    await waitFor(() => expect(forgotPassword).toHaveBeenCalledWith("a@b.co"))
    await waitFor(() =>
      expect(push).toHaveBeenCalledWith("/reset-password?email=a%40b.co")
    )
  })
})
