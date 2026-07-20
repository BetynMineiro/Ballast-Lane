import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { LoginForm } from "./login-form"

const push = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push }),
}))

const login = vi.fn()
vi.mock("@/lib/api/auth", () => ({
  login: (...args: unknown[]) => login(...args),
}))

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}))

describe("LoginForm", () => {
  beforeEach(() => vi.clearAllMocks())

  it("renders email + password and a signup link (no Google/Apple)", () => {
    render(<LoginForm />)
    expect(screen.getByLabelText("Email")).toBeInTheDocument()
    expect(screen.getByLabelText("Password")).toBeInTheDocument()
    expect(
      screen.getByRole("link", { name: /create a client account/i })
    ).toHaveAttribute("href", "/signup")
    expect(screen.queryByText(/google/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/apple/i)).not.toBeInTheDocument()
  })

  it("submits credentials and redirects on success", async () => {
    login.mockResolvedValueOnce({ success: true, data: { accessToken: "t" } })
    render(<LoginForm />)
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "a@b.co" },
    })
    fireEvent.change(screen.getByLabelText("Password"), {
      target: { value: "pw" },
    })
    fireEvent.click(screen.getByRole("button", { name: /sign in/i }))
    await waitFor(() =>
      expect(login).toHaveBeenCalledWith({
        email: "a@b.co",
        password: "pw",
        rememberMe: true,
      })
    )
    await waitFor(() => expect(push).toHaveBeenCalledWith("/ballast"))
  })
})
