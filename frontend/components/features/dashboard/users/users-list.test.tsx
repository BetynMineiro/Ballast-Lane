import { describe, expect, it, vi, beforeEach } from "vitest"
import type { ReactElement } from "react"
import { render, screen, waitFor } from "@testing-library/react"
import { TooltipProvider } from "@/components/ui/tooltip"
import { UsersList } from "./users-list"
import type { UserDto } from "@/lib/api/types"

function renderWithProviders(ui: ReactElement) {
  return render(<TooltipProvider>{ui}</TooltipProvider>)
}

const push = vi.fn()
const replace = vi.fn()
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push, replace, back: vi.fn() }),
  usePathname: () => "/users",
}))

const getUsersPage = vi.fn()
vi.mock("@/lib/api/users", () => ({
  getUsersPage: (...a: unknown[]) => getUsersPage(...a),
  deleteUser: vi.fn(),
  restoreUser: vi.fn(),
  resumeSuspension: vi.fn(),
  suspendUser: vi.fn(),
  unlockUser: vi.fn(),
}))

vi.mock("@/lib/auth/token-storage", () => ({
  getUserIdFromToken: () => "me",
}))

vi.mock("sonner", () => ({ toast: { success: vi.fn(), error: vi.fn() } }))

const sampleUser: UserDto = {
  id: "u1",
  email: "user@one.co",
  userName: "userone",
  phoneNumber: null,
  roles: ["Client"],
  isActive: true,
  isLocked: false,
  isAdminSuspended: false,
  mustResetPassword: false,
  createdAtUtc: "2026-01-01T00:00:00Z",
  updatedAtUtc: null,
}

describe("UsersList", () => {
  beforeEach(() => vi.clearAllMocks())

  it("loads and renders a user row", async () => {
    getUsersPage.mockResolvedValueOnce({
      items: [sampleUser],
      nextCursor: null,
      hasNext: false,
    })
    renderWithProviders(<UsersList />)
    await waitFor(() => expect(getUsersPage).toHaveBeenCalled())
    expect(await screen.findByText("user@one.co")).toBeInTheDocument()
    expect(screen.getByText("Client")).toBeInTheDocument()
  })

  it("shows an empty state when there are no users", async () => {
    getUsersPage.mockResolvedValueOnce({
      items: [],
      nextCursor: null,
      hasNext: false,
    })
    renderWithProviders(<UsersList />)
    expect(await screen.findByText("No users yet.")).toBeInTheDocument()
  })
})
