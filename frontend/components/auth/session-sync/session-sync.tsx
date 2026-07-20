"use client"

import { useLayoutEffect } from "react"
import { usePathname } from "next/navigation"
import { hasTokens } from "@/lib/auth/token-storage"
import { setSessionCookie } from "@/lib/auth/session-cookie"
import { isClient } from "@/lib/core/env"

const PUBLIC_SUFFIXES = [
  "/login",
  "/login/",
  "/signup",
  "/signup/",
  "/confirm-email",
  "/confirm-email/",
  "/forgot-password",
  "/forgot-password/",
  "/reset-password",
  "/reset-password/",
  "/forbidden",
  "/forbidden/",
] as const

function isPublicPath(pathname: string): boolean {
  if (!pathname || pathname === "/") return false
  return PUBLIC_SUFFIXES.some((suffix) => pathname.endsWith(suffix))
}

/**
 * - No session on a protected route → redirect to /login.
 * - With a session: sync the presence cookie (does not redirect away from
 *   /login, so the user can open it to log out / switch account).
 * useLayoutEffect so the redirect runs before paint (avoids flashing the app).
 */
export function SessionSync() {
  const pathname = usePathname()

  useLayoutEffect(() => {
    if (!isClient()) return

    if (!hasTokens()) {
      if (!isPublicPath(pathname)) {
        globalThis.window.location.href = "/login"
      }
      return
    }

    setSessionCookie()
  }, [pathname])

  return null
}
