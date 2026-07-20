"use client"

import { useCallback, useMemo, useState } from "react"
import { useRouter } from "next/navigation"
import { toast } from "sonner"
import type { UserDto } from "@/lib/api/types"
import {
  Table,
  TableBody,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"
import {
  deleteUser,
  getUsersPage,
  restoreUser,
  resumeSuspension,
  suspendUser,
  unlockUser,
} from "@/lib/api/users"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"
import { useCursorList } from "@/lib/hooks/use-cursor-list"
import { getUserIdFromToken } from "@/lib/auth/token-storage"
import { DashboardListToolbar } from "@/components/features/shared/list-toolbar"
import { DashboardListPagination } from "@/components/features/shared/list-pagination"
import {
  ListTableEmptyRow,
  ListTableErrorRow,
  ListTableSkeletonRows,
} from "@/components/features/shared/list-table-skeleton"
import { Button } from "@/components/ui/button"
import { UsersListRow } from "./users-list-row"

const PAGE_SIZE = 10

type UserFilters = { q: string; status: ActiveState }

export function UsersList() {
  const router = useRouter()
  const [pendingUserId, setPendingUserId] = useState<string | null>(null)
  const currentUserId = useMemo(() => getUserIdFromToken(), [])

  const fetchPage = useCallback(
    ({ cursor, filters }: { cursor: string | null; filters: UserFilters }) =>
      getUsersPage({
        pageSize: PAGE_SIZE,
        cursor,
        searchText: filters.q.trim() || null,
        activeState: filters.status,
      }),
    []
  )

  const {
    items,
    loading,
    hasNext,
    cursor,
    error,
    filters,
    setFilter,
    loadMore,
    reload,
    patchItem,
    removeItem,
  } = useCursorList<UserDto, UserFilters>({
    defaultFilters: { q: "", status: ActiveStateValue.Active },
    debounceKeys: ["q"],
    fetchPage,
  })

  const applyActiveChange = useCallback(
    (userId: string, nextActive: boolean) => {
      const stillMatches =
        filters.status === ActiveStateValue.All ||
        (filters.status === ActiveStateValue.Active && nextActive) ||
        (filters.status === ActiveStateValue.Inactive && !nextActive)
      if (stillMatches) {
        patchItem(userId, { isActive: nextActive })
      } else {
        removeItem(userId)
      }
    },
    [filters.status, patchItem, removeItem]
  )

  const handleDeactivate = useCallback(
    async (userId: string) => {
      setPendingUserId(userId)
      try {
        const result = await deleteUser(userId)
        if (result.success) {
          applyActiveChange(userId, false)
          toast.success("User deactivated.")
        } else {
          toast.error("Could not deactivate user.")
        }
      } catch {
        toast.error("Could not deactivate user.")
      } finally {
        setPendingUserId(null)
      }
    },
    [applyActiveChange]
  )

  const handleRestore = useCallback(
    async (userId: string) => {
      setPendingUserId(userId)
      try {
        const result = await restoreUser(userId)
        if (result.success) {
          applyActiveChange(userId, true)
          toast.success("User restored.")
        } else {
          toast.error("Could not restore user.")
        }
      } catch {
        toast.error("Could not restore user.")
      } finally {
        setPendingUserId(null)
      }
    },
    [applyActiveChange]
  )

  const handleUnlock = useCallback(
    async (userId: string) => {
      setPendingUserId(userId)
      try {
        const result = await unlockUser(userId)
        if (result.success) {
          reload()
          toast.success("User unlocked.")
        } else {
          toast.error("Could not unlock user.")
        }
      } catch {
        toast.error("Could not unlock user.")
      } finally {
        setPendingUserId(null)
      }
    },
    [reload]
  )

  const handleSuspend = useCallback(
    async (userId: string) => {
      setPendingUserId(userId)
      try {
        const result = await suspendUser(userId)
        if (result.success) {
          reload()
          toast.success("User suspended.")
        } else {
          toast.error("Could not suspend user.")
        }
      } catch {
        toast.error("Could not suspend user.")
      } finally {
        setPendingUserId(null)
      }
    },
    [reload]
  )

  const handleResumeSuspension = useCallback(
    async (userId: string) => {
      setPendingUserId(userId)
      try {
        const result = await resumeSuspension(userId)
        if (result.success) {
          reload()
          toast.success("Account resumed.")
        } else {
          toast.error("Could not resume account.")
        }
      } catch {
        toast.error("Could not resume account.")
      } finally {
        setPendingUserId(null)
      }
    },
    [reload]
  )

  return (
    <div className="space-y-4">
      <DashboardListToolbar
        searchPlaceholder="Search users…"
        searchText={filters.q}
        onSearchTextChange={(v) => setFilter("q", v)}
        activeState={filters.status}
        onActiveStateChange={(v) => setFilter("status", v)}
        loadingText={loading ? "Loading…" : null}
        activeStateAllLabel="All"
        activeStateActiveLabel="Active"
        activeStateInactiveLabel="Inactive"
        showAddButton
        addLabel="Add user"
        onAddClick={() => router.push("/users/new")}
      />

      <div className="rounded-md border">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Email</TableHead>
              <TableHead>Username</TableHead>
              <TableHead>Roles</TableHead>
              <TableHead>Status</TableHead>
              <TableHead className="min-w-[96px] text-right">Actions</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {loading && items.length === 0 ? (
              <ListTableSkeletonRows columns={5} />
            ) : error && items.length === 0 ? (
              <ListTableErrorRow columns={5} onRetry={reload} />
            ) : items.length === 0 ? (
              filters.q.trim() ? (
                <ListTableEmptyRow
                  columns={5}
                  message="No users match your search."
                />
              ) : (
                <ListTableEmptyRow
                  columns={5}
                  message="No users yet."
                  action={
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => router.push("/users/new")}
                    >
                      Add user
                    </Button>
                  }
                />
              )
            ) : (
              items.map((u) => (
                <UsersListRow
                  key={u.id}
                  user={u}
                  currentUserId={currentUserId}
                  pendingUserId={pendingUserId}
                  onRestore={handleRestore}
                  onUnlock={handleUnlock}
                  onResumeSuspension={handleResumeSuspension}
                  onSuspend={handleSuspend}
                  onDeactivate={handleDeactivate}
                />
              ))
            )}
          </TableBody>
        </Table>
      </div>

      <DashboardListPagination
        hasNext={hasNext}
        loading={loading}
        cursor={cursor}
        onNext={() => loadMore()}
        previousLabel="Previous"
        nextLabel="Next"
        moreResultsLabel="More results available"
        endOfResultsLabel="End of results"
      />
    </div>
  )
}
