import type { Metadata } from "next"
import Link from "next/link"
import { Button } from "@/components/ui/button"

export const metadata: Metadata = {
  title: "Page not found",
}

export default function NotFound() {
  return (
    <main className="flex min-h-[100dvh] min-h-svh flex-col items-center justify-center gap-6 px-4 py-12 text-center">
      <div className="space-y-2">
        <p className="text-muted-foreground font-mono text-sm tracking-widest tabular-nums">
          404
        </p>
        <h1 className="text-3xl font-semibold tracking-tight text-balance">
          We couldn&apos;t find that page
        </h1>
        <p className="text-muted-foreground mx-auto max-w-md text-sm text-pretty">
          The page you&apos;re looking for was moved, renamed, or never existed.
        </p>
      </div>
      <Button asChild>
        <Link href="/ballast">Back to projects</Link>
      </Button>
    </main>
  )
}
