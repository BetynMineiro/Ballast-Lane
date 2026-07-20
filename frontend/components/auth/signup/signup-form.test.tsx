import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { SignupForm } from "./signup-form"

const push = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push }),
}))

const register = vi.fn()
vi.mock("@/lib/api/auth", () => ({
  register: (...args: unknown[]) => register(...args),
}))

const toastError = vi.fn()
vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: (...a: unknown[]) => toastError(...a) },
}))

describe("SignupForm", () => {
  beforeEach(() => vi.clearAllMocks())

  it("registers and redirects to /confirm-email on success", async () => {
    register.mockResolvedValueOnce({ success: true })
    render(<SignupForm />)
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "new@user.co" },
    })
    fireEvent.change(screen.getByLabelText("Username"), {
      target: { value: "newbie" },
    })
    fireEvent.change(screen.getByLabelText("Password"), {
      target: { value: "Passw0rd!" },
    })
    fireEvent.change(screen.getByLabelText("Confirm password"), {
      target: { value: "Passw0rd!" },
    })
    fireEvent.click(screen.getByRole("button", { name: /create account/i }))
    await waitFor(() =>
      expect(register).toHaveBeenCalledWith({
        email: "new@user.co",
        userName: "newbie",
        password: "Passw0rd!",
      })
    )
    await waitFor(() =>
      expect(push).toHaveBeenCalledWith("/confirm-email?email=new%40user.co")
    )
  })

  it("rejects mismatched passwords without calling register", async () => {
    render(<SignupForm />)
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "new@user.co" },
    })
    fireEvent.change(screen.getByLabelText("Username"), {
      target: { value: "newbie" },
    })
    fireEvent.change(screen.getByLabelText("Password"), {
      target: { value: "Passw0rd!" },
    })
    fireEvent.change(screen.getByLabelText("Confirm password"), {
      target: { value: "different" },
    })
    fireEvent.click(screen.getByRole("button", { name: /create account/i }))
    await waitFor(() => expect(toastError).toHaveBeenCalled())
    expect(register).not.toHaveBeenCalled()
  })
})
