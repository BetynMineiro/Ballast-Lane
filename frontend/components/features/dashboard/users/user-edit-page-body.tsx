"use client"

import { useSearchParams } from "next/navigation"
import Link from "next/link"
import { Button } from "@/components/ui/button"
import { UserEditForm } from "./user-edit-form"

/**
 * Reads `?id=` on the client so the route stays statically renderable.
 */
export function UserEditPageBody() {
  const searchParams = useSearchParams()
  const userId = searchParams.get("id")?.trim() ?? ""

  if (!userId) {
    return (
      <div className="space-y-4">
        <p className="text-muted-foreground text-sm">No user id provided.</p>
        <Button variant="outline" asChild>
          <Link href="/users">Back to list</Link>
        </Button>
      </div>
    )
  }

  return <UserEditForm userId={userId} />
}
