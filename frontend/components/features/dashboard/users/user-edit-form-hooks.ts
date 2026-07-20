"use client"

import { useEffect, useState } from "react"
import { toast } from "sonner"
import { ActiveState as ActiveStateValue } from "@/lib/api/active-state"
import { getRolesPage, type RoleItemDto } from "@/lib/api/roles"
import { getUser } from "@/lib/api/users"
import type { UserDto } from "@/lib/api/types"

export function useUserEditLoad(
  userId: string,
  applyLoaded: (data: UserDto) => void
) {
  const [loadState, setLoadState] = useState<"idle" | "loading" | "error">(
    "loading"
  )
  const [loadError, setLoadError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    void (async () => {
      await Promise.resolve()
      if (cancelled) return
      setLoadState("loading")
      setLoadError(null)
      try {
        const user = await getUser(userId)
        if (cancelled) return
        applyLoaded(user)
        setLoadState("idle")
      } catch (e) {
        if (cancelled) return
        setLoadState("error")
        setLoadError(e instanceof Error ? e.message : "Could not load user.")
      }
    })()

    return () => {
      cancelled = true
    }
  }, [applyLoaded, userId])

  return { loadState, loadError }
}

export function useUserEditRoleItems() {
  const [roleItems, setRoleItems] = useState<RoleItemDto[]>([])
  const [rolesLoading, setRolesLoading] = useState(true)

  useEffect(() => {
    let cancelled = false
    void (async () => {
      await Promise.resolve()
      if (cancelled) return
      setRolesLoading(true)
      try {
        const page = await getRolesPage({
          pageSize: 500,
          cursor: null,
          searchText: null,
          activeState: ActiveStateValue.Active,
        })
        if (!cancelled) {
          setRoleItems(page.items.filter((r) => r.isActive))
        }
      } catch {
        if (!cancelled) {
          toast.error("Could not load roles.")
        }
      } finally {
        if (!cancelled) setRolesLoading(false)
      }
    })()
    return () => {
      cancelled = true
    }
  }, [])

  return { roleItems, rolesLoading }
}
