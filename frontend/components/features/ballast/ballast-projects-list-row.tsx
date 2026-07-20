"use client"

import Link from "next/link"
import { useRouter } from "next/navigation"
import { PencilIcon, RotateCcwIcon } from "lucide-react"
import type { BallastProjectItemDto } from "@/lib/api/ballast"
import { Button } from "@/components/ui/button"
import { TableCell, TableRow } from "@/components/ui/table/table"
import { cn } from "@/lib/core/utils"
import { ListRowActionTooltip } from "../shared/list-row-action-tooltip"
import {
  editableTableRowA11yProps,
  stopRowDoubleClickNavigation,
} from "../shared/list-row-double-click"
import { ConfirmDeleteAction } from "../shared/confirm-delete-action"
import { BallastProjectListPipelineCell } from "@/components/features/ballast/ballast-project-list-pipeline-cell"

function formatCreatedAt(iso: string): string {
  try {
    return new Date(iso).toLocaleString(undefined, {
      dateStyle: "short",
      timeStyle: "short",
    })
  } catch {
    return iso
  }
}

function formatExpectedDate(isoDate: string | null): string {
  if (!isoDate) return "—"
  try {
    const [y, m, d] = isoDate.split("-").map(Number)
    if (!y || !m || !d) return isoDate
    return new Date(y, m - 1, d).toLocaleDateString(undefined, {
      dateStyle: "short",
    })
  } catch {
    return isoDate
  }
}

/**
 * Stateless row for the projects grid. Holds no list state — it renders one
 * project and delegates delete/restore to the container via callbacks.
 */
export function BallastProjectsListRow({
  project,
  pendingDelete,
  pendingRestore,
  onDelete,
  onRestore,
}: Readonly<{
  project: BallastProjectItemDto
  pendingDelete: boolean
  pendingRestore: boolean
  onDelete: (id: string) => void
  onRestore: (id: string) => void
}>) {
  const router = useRouter()
  const editHref = `/ballast/edit?id=${encodeURIComponent(project.id)}`
  const goEdit = () => router.push(editHref)
  const pipelineRunning =
    project.latestPipelineStatus?.trim().toLowerCase() === "running"

  return (
    <TableRow
      className={cn(
        "cursor-pointer",
        pipelineRunning && "bg-primary/[0.06] dark:bg-primary/10"
      )}
      title="Double-click to edit"
      {...editableTableRowA11yProps(goEdit)}
    >
      <TableCell className="font-medium">{project.name}</TableCell>
      <TableCell className="max-w-[360px] truncate">
        {project.description ?? "—"}
      </TableCell>
      <TableCell className="text-muted-foreground whitespace-nowrap">
        {formatExpectedDate(project.expectedDate)}
      </TableCell>
      <TableCell className="text-muted-foreground">
        {formatCreatedAt(project.createdAtUtc)}
      </TableCell>
      <TableCell className="whitespace-nowrap">
        <BallastProjectListPipelineCell status={project.latestPipelineStatus} />
      </TableCell>
      <TableCell>
        {project.isActive === false ? "Inactive" : "Active"}
      </TableCell>
      <TableCell
        className="text-right"
        onDoubleClick={stopRowDoubleClickNavigation}
      >
        <div className="flex items-center justify-end gap-0.5">
          <ListRowActionTooltip label="Edit project">
            <Button variant="ghost" size="icon-xs" asChild>
              <Link href={editHref} aria-label="Edit project">
                <PencilIcon className="size-4" />
              </Link>
            </Button>
          </ListRowActionTooltip>
          {project.isActive === false ? (
            <ConfirmDeleteAction
              disabled={pendingRestore}
              ariaLabel="Restore project"
              confirmTitle="Restore this project?"
              confirmDescription="The project will be active again and visible in default lists."
              cancelLabel="Cancel"
              confirmActionLabel="Restore"
              onConfirm={() => onRestore(project.id)}
              Icon={RotateCcwIcon}
              confirmDestructive={false}
            />
          ) : null}
          {project.isActive ? (
            <ConfirmDeleteAction
              disabled={pendingDelete}
              ariaLabel="Delete project"
              confirmTitle="Delete this project?"
              confirmDescription="This action cannot be undone."
              cancelLabel="Cancel"
              confirmActionLabel="Delete"
              onConfirm={() => onDelete(project.id)}
            />
          ) : null}
        </div>
      </TableCell>
    </TableRow>
  )
}
