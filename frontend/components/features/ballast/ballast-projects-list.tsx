"use client"

import { useCallback, useEffect, useRef, useState } from "react"
import { useRouter } from "next/navigation"
import { toast } from "sonner"
import {
  deleteBallastProject,
  getProjectsPage,
  restoreBallastProject,
  type BallastProjectItemDto,
} from "@/lib/api/ballast"
import {
  ActiveState as ActiveStateValue,
  type ActiveState,
} from "@/lib/api/active-state"
import { useCursorList } from "@/lib/hooks/use-cursor-list"
import {
  Table,
  TableBody,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table/table"
import { DashboardListToolbar } from "../shared/list-toolbar"
import { DashboardListPagination } from "../shared/list-pagination"
import {
  ListTableEmptyRow,
  ListTableErrorRow,
  ListTableSkeletonRows,
} from "../shared/list-table-skeleton"
import { Button } from "@/components/ui/button"
import { BallastProjectsListRow } from "./ballast-projects-list-row"

const PAGE_SIZE = 10

type ProjectFilters = { q: string; status: ActiveState }

export function BallastProjectsList() {
  const router = useRouter()
  const [deletingId, setDeletingId] = useState<string | null>(null)
  const [restoringId, setRestoringId] = useState<string | null>(null)

  const fetchPage = useCallback(
    ({ cursor, filters }: { cursor: string | null; filters: ProjectFilters }) =>
      getProjectsPage({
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
  } = useCursorList<BallastProjectItemDto, ProjectFilters>({
    defaultFilters: { q: "", status: ActiveStateValue.Active },
    debounceKeys: ["q"],
    fetchPage,
  })

  // Keep the latest status live while any loaded project is running.
  const reloadRef = useRef(reload)
  useEffect(() => {
    reloadRef.current = reload
  }, [reload])

  useEffect(() => {
    const hasRunning = items.some(
      (row) => row.latestPipelineStatus?.trim().toLowerCase() === "running"
    )
    if (!hasRunning) return
    const id = window.setInterval(() => reloadRef.current(), 4500)
    return () => window.clearInterval(id)
  }, [items])

  const applyActiveChange = useCallback(
    (id: string, nextActive: boolean) => {
      const stillMatches =
        filters.status === ActiveStateValue.All ||
        (filters.status === ActiveStateValue.Active && nextActive) ||
        (filters.status === ActiveStateValue.Inactive && !nextActive)
      if (stillMatches) {
        patchItem(id, { isActive: nextActive })
      } else {
        removeItem(id)
      }
    },
    [filters.status, patchItem, removeItem]
  )

  const handleDelete = useCallback(
    async (id: string) => {
      setDeletingId(id)
      try {
        const result = await deleteBallastProject(id)
        if (result.success) {
          applyActiveChange(id, false)
          toast.success("Project deleted.")
        } else {
          toast.error("Could not delete project.")
        }
      } catch {
        toast.error("Could not delete project.")
      } finally {
        setDeletingId(null)
      }
    },
    [applyActiveChange]
  )

  const handleRestore = useCallback(
    async (id: string) => {
      setRestoringId(id)
      try {
        await restoreBallastProject(id)
        applyActiveChange(id, true)
        toast.success("Project restored.")
      } catch {
        toast.error("Could not restore project.")
      } finally {
        setRestoringId(null)
      }
    },
    [applyActiveChange]
  )

  return (
    <div className="space-y-4">
      <DashboardListToolbar
        searchPlaceholder="Search project name or description..."
        searchText={filters.q}
        onSearchTextChange={(v) => setFilter("q", v)}
        activeState={filters.status}
        onActiveStateChange={(v) => setFilter("status", v)}
        loadingText={loading ? "Loading..." : null}
        activeStateAllLabel="All"
        activeStateActiveLabel="Active"
        activeStateInactiveLabel="Inactive"
        showActiveStateFilter
        showAddButton
        addLabel="Add"
        onAddClick={() => router.push("/ballast/new")}
      />

      <div className="rounded-md border">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Name</TableHead>
              <TableHead>Description</TableHead>
              <TableHead className="whitespace-nowrap">Expected date</TableHead>
              <TableHead className="whitespace-nowrap">Created</TableHead>
              <TableHead className="whitespace-nowrap">Pipeline</TableHead>
              <TableHead>Status</TableHead>
              <TableHead className="w-[104px] text-right">Actions</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {loading && items.length === 0 ? (
              <ListTableSkeletonRows columns={7} />
            ) : error && items.length === 0 ? (
              <ListTableErrorRow columns={7} onRetry={reload} />
            ) : items.length === 0 ? (
              filters.q.trim() ? (
                <ListTableEmptyRow
                  columns={7}
                  message="No projects match your search."
                />
              ) : (
                <ListTableEmptyRow
                  columns={7}
                  message="No projects yet."
                  action={
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => router.push("/ballast/new")}
                    >
                      Add project
                    </Button>
                  }
                />
              )
            ) : (
              items.map((row) => (
                <BallastProjectsListRow
                  key={row.id}
                  project={row}
                  pendingDelete={deletingId === row.id}
                  pendingRestore={restoringId === row.id}
                  onDelete={(id) => {
                    handleDelete(id).catch(() => {})
                  }}
                  onRestore={(id) => {
                    handleRestore(id).catch(() => {})
                  }}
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
