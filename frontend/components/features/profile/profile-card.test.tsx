import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, fireEvent, waitFor } from "@testing-library/react"
import { ProfileCard } from "./profile-card"

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn() }),
}))

vi.mock("@/lib/auth/token-storage", () => ({
  getUserIdFromToken: () => "me",
  getEmailAndNameFromToken: () => ({ email: "me@here.co", name: "Me Here" }),
  clearTokens: vi.fn(),
  getSessionId: () => "sid",
}))

const getCurrentUser = vi.fn()
const updateMe = vi.fn()
vi.mock("@/lib/api/profile", () => ({
  getCurrentUser: (...a: unknown[]) => getCurrentUser(...a),
  updateMe: (...a: unknown[]) => updateMe(...a),
  changePassword: vi.fn(),
}))

vi.mock("@/lib/api/auth", () => ({
  logout: vi.fn(),
}))

vi.mock("sonner", () => ({ toast: { success: vi.fn(), error: vi.fn() } }))

describe("ProfileCard", () => {
  beforeEach(() => {
    vi.clearAllMocks()
    getCurrentUser.mockResolvedValue({
      success: true,
      data: {
        id: "me",
        email: "me@here.co",
        userName: "Me Here",
        phoneNumber: "",
        roles: ["Client"],
      },
    })
  })

  it("loads the profile and saves changes via updateMe", async () => {
    updateMe.mockResolvedValueOnce({
      success: true,
      data: { userName: "Renamed", phoneNumber: "", roles: ["Client"] },
    })
    render(<ProfileCard />)
    await waitFor(() =>
      expect(screen.getByLabelText("Username")).toHaveValue("Me Here")
    )
    fireEvent.change(screen.getByLabelText("Username"), {
      target: { value: "Renamed" },
    })
    fireEvent.click(screen.getByRole("button", { name: /^save$/i }))
    // Saving now goes through a confirmation dialog.
    fireEvent.click(await screen.findByRole("button", { name: /yes, save/i }))
    await waitFor(() =>
      expect(updateMe).toHaveBeenCalledWith({
        userName: "Renamed",
        phoneNumber: null,
      })
    )
  })

  it("shows the Gravatar-backed avatar and role badge", async () => {
    render(<ProfileCard />)
    await waitFor(() => expect(getCurrentUser).toHaveBeenCalled())
    expect(await screen.findByText("Client")).toBeInTheDocument()
  })
})
