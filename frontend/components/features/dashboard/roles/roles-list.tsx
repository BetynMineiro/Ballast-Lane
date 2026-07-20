"use client"

import { useCallback } from "react"
import { useCursorList } from "@/lib/hooks/use-cursor-list"
import { getRolesPage, type RoleItemDto } from "@/lib/api/roles"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"
import { DashboardListToolbar } from "@/components/features/shared/list-toolbar"
import { DashboardListPagination } from "@/components/features/shared/list-pagination"
import {
  ListTableEmptyRow,
  ListTableErrorRow,
  ListTableSkeletonRows,
} from "@/components/features/shared/list-table-skeleton"

const PAGE_SIZE = 10

type RoleFilters = { q: string; status: ActiveState }

export function RolesList() {
  const fetchPage = useCallback(
    ({ cursor, filters }: { cursor: string | null; filters: RoleFilters }) =>
      getRolesPage({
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
  } = useCursorList<RoleItemDto, RoleFilters>({
    defaultFilters: { q: "", status: ActiveStateValue.Active },
    debounceKeys: ["q"],
    fetchPage,
  })

  return (
    <div className="space-y-4">
      <DashboardListToolbar
        searchPlaceholder="Search roles…"
        searchText={filters.q}
        onSearchTextChange={(v) => setFilter("q", v)}
        activeState={filters.status}
        onActiveStateChange={(v) => setFilter("status", v)}
        loadingText={loading ? "Loading…" : null}
        activeStateAllLabel="All"
        activeStateActiveLabel="Active"
        activeStateInactiveLabel="Inactive"
      />

      <div className="rounded-md border">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Name</TableHead>
              <TableHead>Status</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {loading && items.length === 0 ? (
              <ListTableSkeletonRows columns={2} />
            ) : error && items.length === 0 ? (
              <ListTableErrorRow columns={2} onRetry={reload} />
            ) : items.length === 0 ? (
              <ListTableEmptyRow
                columns={2}
                message={
                  filters.q.trim()
                    ? "No roles match your search."
                    : "No roles yet."
                }
              />
            ) : (
              items.map((r) => (
                <TableRow key={r.id}>
                  <TableCell>{r.name}</TableCell>
                  <TableCell>
                    {r.isActive === false ? "Inactive" : "Active"}
                  </TableCell>
                </TableRow>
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
