import type { Metadata } from "next"
import Link from "next/link"
import { Button } from "@/components/ui/button"

export const metadata: Metadata = {
  title: "Access denied",
}

export default function ForbiddenPage() {
  return (
    <main className="flex min-h-[100dvh] min-h-svh flex-col items-center justify-center gap-6 px-4 py-12 text-center">
      <div className="space-y-2">
        <h1 className="text-3xl font-semibold tracking-tight">Access denied</h1>
        <p className="text-muted-foreground max-w-md text-sm">
          You don&apos;t have permission to view this page. If you think this is
          a mistake, contact an administrator.
        </p>
      </div>
      <div className="flex flex-wrap items-center justify-center gap-3">
        <Button asChild>
          <Link href="/ballast">Back home</Link>
        </Button>
        <Button variant="outline" asChild>
          <Link href="/login">Go to sign in</Link>
        </Button>
      </div>
    </main>
  )
}
