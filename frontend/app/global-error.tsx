"use client"

import { useEffect } from "react"

export default function GlobalError({
  error,
  reset,
}: Readonly<{
  error: Error & { digest?: string }
  reset: () => void
}>) {
  useEffect(() => {
    console.error(error)
  }, [error])

  // global-error replaces the root layout, so it must render its own <html>/<body>.
  return (
    <html lang="en">
      <body className="min-h-[100dvh] antialiased">
        <main className="flex min-h-[100dvh] flex-col items-center justify-center gap-6 px-4 py-12 text-center">
          <div className="space-y-2">
            <h1 className="text-3xl font-semibold tracking-tight">
              Something went wrong
            </h1>
            <p className="mx-auto max-w-md text-sm text-gray-500">
              The app hit an unexpected error. Reload to try again.
            </p>
          </div>
          <button
            type="button"
            onClick={reset}
            className="inline-flex h-9 items-center justify-center rounded-lg bg-gray-900 px-4 text-sm font-medium text-white"
          >
            Reload
          </button>
        </main>
      </body>
    </html>
  )
}
