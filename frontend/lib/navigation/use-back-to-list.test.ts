import { renderHook } from "@testing-library/react"
import { beforeEach, describe, expect, it, vi } from "vitest"

import { useBackToList } from "./use-back-to-list"

const { push, back } = vi.hoisted(() => ({ push: vi.fn(), back: vi.fn() }))

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push, back }),
}))

describe("useBackToList", () => {
  beforeEach(() => {
    push.mockClear()
    back.mockClear()
  })

  it("pushes to the list (never back) when the unsaved-changes guard is armed", () => {
    // A prior in-app history entry exists, so back() would normally be used.
    window.history.pushState({}, "")
    expect(window.history.length).toBeGreaterThan(1)
    const { result } = renderHook(() => useBackToList())

    // Guard armed (form dirty, e.g. right after a successful save).
    result.current("/users", true)

    // Must push: a router.back() would be swallowed by the guard's history
    // sentinel and re-open the "Discard changes?" dialog after saving.
    expect(push).toHaveBeenCalledWith("/users")
    expect(back).not.toHaveBeenCalled()
  })

  it("goes back when clean and a prior history entry exists (restores list filters)", () => {
    window.history.pushState({}, "")
    const { result } = renderHook(() => useBackToList())

    result.current("/users", false)

    expect(back).toHaveBeenCalledTimes(1)
    expect(push).not.toHaveBeenCalled()
  })
})
