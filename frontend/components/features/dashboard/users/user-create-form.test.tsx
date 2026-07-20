import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { UserCreateForm } from "./user-create-form"

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), back: vi.fn() }),
}))

const getRolesPage = vi.fn()
const createUser = vi.fn()
vi.mock("@/lib/api/roles", () => ({
  getRolesPage: (...a: unknown[]) => getRolesPage(...a),
}))
vi.mock("@/lib/api/users", () => ({
  createUser: (...a: unknown[]) => createUser(...a),
}))

const toastError = vi.fn()
vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: (...a: unknown[]) => toastError(...a) },
}))

describe("UserCreateForm", () => {
  beforeEach(() => {
    vi.clearAllMocks()
    getRolesPage.mockResolvedValue({
      items: [{ id: "r1", name: "Client", isActive: true }],
      nextCursor: null,
      hasNext: false,
    })
  })

  it("loads roles and creates a user through the confirm dialog", async () => {
    createUser.mockResolvedValueOnce({ success: true, data: { id: "u1" } })
    render(<UserCreateForm />)
    expect(await screen.findByText("Client")).toBeInTheDocument()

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
    fireEvent.click(screen.getByRole("button", { name: /create user/i }))

    const confirm = await screen.findByRole("button", { name: /yes, create/i })
    fireEvent.click(confirm)

    await waitFor(() =>
      expect(createUser).toHaveBeenCalledWith(
        expect.objectContaining({
          email: "new@user.co",
          userName: "newbie",
          password: "Passw0rd!",
        })
      )
    )
  })

  it("rejects a weak password", async () => {
    render(<UserCreateForm />)
    expect(await screen.findByText("Client")).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText("Email"), {
      target: { value: "new@user.co" },
    })
    fireEvent.change(screen.getByLabelText("Username"), {
      target: { value: "newbie" },
    })
    fireEvent.change(screen.getByLabelText("Password"), {
      target: { value: "weak" },
    })
    fireEvent.change(screen.getByLabelText("Confirm password"), {
      target: { value: "weak" },
    })
    fireEvent.click(screen.getByRole("button", { name: /create user/i }))
    await waitFor(() => expect(toastError).toHaveBeenCalled())
    expect(createUser).not.toHaveBeenCalled()
  })
})
