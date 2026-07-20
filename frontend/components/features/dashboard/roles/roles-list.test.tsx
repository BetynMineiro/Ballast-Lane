import { describe, expect, it, vi, beforeEach } from "vitest"
import { render, screen, waitFor } from "@testing-library/react"
import { RolesList } from "./roles-list"

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn() }),
  usePathname: () => "/roles",
}))

const getRolesPage = vi.fn()
vi.mock("@/lib/api/roles", () => ({
  getRolesPage: (...a: unknown[]) => getRolesPage(...a),
}))

describe("RolesList", () => {
  beforeEach(() => vi.clearAllMocks())

  it("renders roles from the page", async () => {
    getRolesPage.mockResolvedValueOnce({
      items: [
        { id: "r1", name: "Admin", isActive: true },
        { id: "r2", name: "Client", isActive: true },
      ],
      nextCursor: null,
      hasNext: false,
    })
    render(<RolesList />)
    await waitFor(() => expect(getRolesPage).toHaveBeenCalled())
    expect(await screen.findByText("Admin")).toBeInTheDocument()
    expect(screen.getByText("Client")).toBeInTheDocument()
  })
})
