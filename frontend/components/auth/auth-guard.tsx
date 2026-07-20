"use client"

import { useLayoutEffect, useState } from "react"
import { hasTokens } from "@/lib/auth/token-storage"
import { isClient } from "@/lib/core/env"
import { Loader2Icon } from "lucide-react"

/**
 * Route guard: renders children only when tokens exist (authenticated user).
 * Otherwise shows a loader; SessionSync (mounted in the root layout) handles
 * the redirect to /login. Avoids flashing the app before the redirect.
 */
export function AuthGuard({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const [ready, setReady] = useState(false)
  const authenticated = ready && hasTokens()

  useLayoutEffect(() => {
    if (!isClient()) return
    queueMicrotask(() => setReady(true))
  }, [])

  if (!ready) {
    return null
  }

  if (!authenticated) {
    return (
      <div className="flex min-h-svh items-center justify-center">
        <Loader2Icon
          className="text-muted-foreground size-8 animate-spin"
          aria-hidden
        />
      </div>
    )
  }

  return <>{children}</>
}
