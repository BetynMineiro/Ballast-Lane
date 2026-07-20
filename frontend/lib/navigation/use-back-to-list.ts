"use client"

import { useCallback } from "react"
import { useRouter } from "next/navigation"

/**
 * "Back to the list" navigation that preserves the list's URL filters.
 * When we arrived from within the app (history has a prior entry), `back()`
 * restores the exact filtered list URL. On a direct load / fresh tab, fall back
 * to the bare list route.
 *
 * Pass `guardArmed` when leaving a form that renders `UnsavedChangesGuard` while
 * it is dirty: the guard has pushed a history sentinel and listens for popstate,
 * so a `router.back()` would be swallowed by that sentinel and re-open the
 * "Discard changes?" dialog — even right after a successful save. A programmatic
 * `router.push` is not intercepted by the guard, so leave via push in that case.
 * When the form is clean (`guardArmed` false), `back()` still restores filters.
 */
export function useBackToList() {
  const router = useRouter()
  return useCallback(
    (listPath: string, guardArmed = false) => {
      if (
        !guardArmed &&
        typeof window !== "undefined" &&
        window.history.length > 1
      ) {
        router.back()
      } else {
        router.push(listPath)
      }
    },
    [router]
  )
}
