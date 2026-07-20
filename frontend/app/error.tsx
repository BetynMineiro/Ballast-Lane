"use client"

import { useEffect } from "react"
import Link from "next/link"
import { Button } from "@/components/ui/button"

export default function Error({
  error,
  reset,
}: Readonly<{
  error: Error & { digest?: string }
  reset: () => void
}>) {
  useEffect(() => {
    // Surface the failure to the console for diagnostics.
    console.error(error)
  }, [error])

  return (
    <main className="flex min-h-[100dvh] min-h-svh flex-col items-center justify-center gap-6 px-4 py-12 text-center">
      <div className="space-y-2">
        <h1 className="text-3xl font-semibold tracking-tight text-balance">
          Something went wrong
        </h1>
        <p className="text-muted-foreground mx-auto max-w-md text-sm text-pretty">
          We couldn&apos;t load this page. Try again, and if it keeps failing
          contact an administrator.
        </p>
      </div>
      <div className="flex flex-wrap items-center justify-center gap-3">
        <Button type="button" onClick={reset}>
          Try again
        </Button>
        <Button variant="outline" asChild>
          <Link href="/ballast">Back to projects</Link>
        </Button>
      </div>
    </main>
  )
}
