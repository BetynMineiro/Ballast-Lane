import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { ConfirmEmailForm } from "./confirm-email-form"

const push = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push }),
  useSearchParams: () => new URLSearchParams("email=pre%40fill.co"),
}))

const confirmEmail = vi.fn()
const resendConfirmation = vi.fn()
vi.mock("@/lib/api/auth", () => ({
  confirmEmail: (...a: unknown[]) => confirmEmail(...a),
  resendConfirmation: (...a: unknown[]) => resendConfirmation(...a),
}))

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}))

describe("ConfirmEmailForm", () => {
  beforeEach(() => vi.clearAllMocks())

  it("prefills the email from the query string", async () => {
    render(<ConfirmEmailForm />)
    await waitFor(() =>
      expect(screen.getByLabelText("Email")).toHaveValue("pre@fill.co")
    )
  })

  it("confirms the code and redirects to /login", async () => {
    confirmEmail.mockResolvedValueOnce({ success: true })
    render(<ConfirmEmailForm />)
    await waitFor(() =>
      expect(screen.getByLabelText("Email")).toHaveValue("pre@fill.co")
    )
    fireEvent.change(screen.getByLabelText("Confirmation code"), {
      target: { value: "abc123" },
    })
    fireEvent.click(screen.getByRole("button", { name: /confirm email/i }))
    await waitFor(() =>
      expect(confirmEmail).toHaveBeenCalledWith({
        email: "pre@fill.co",
        code: "ABC123",
      })
    )
    await waitFor(() => expect(push).toHaveBeenCalledWith("/login"))
  })
})
