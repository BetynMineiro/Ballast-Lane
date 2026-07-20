import type { ReactNode } from "react"
import { AlertCircleIcon, InboxIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { TableCell, TableRow } from "@/components/ui/table/table"

/**
 * Skeleton rows shaped like the list table body. Render while a list is loading
 * its first page (replaces the bare "Loading…" text / empty row).
 */
export function ListTableSkeletonRows({
  columns,
  rows = 5,
}: Readonly<{ columns: number; rows?: number }>) {
  return (
    <>
      {Array.from({ length: rows }).map((_, rowIndex) => (
        <TableRow key={rowIndex} className="hover:bg-transparent">
          {Array.from({ length: columns }).map((__, cellIndex) => (
            <TableCell key={cellIndex}>
              <Skeleton
                className="h-4"
                style={{
                  // Vary width so rows don't read as a rigid grid.
                  width: `${55 + ((rowIndex * 7 + cellIndex * 13) % 40)}%`,
                }}
              />
            </TableCell>
          ))}
        </TableRow>
      ))}
    </>
  )
}

/**
 * Composed empty state for a list — an icon, a message and an optional CTA,
 * instead of a bare "No results." cell.
 */
export function ListTableEmptyRow({
  columns,
  message = "No results.",
  icon,
  action,
}: Readonly<{
  columns: number
  message?: string
  icon?: ReactNode
  action?: ReactNode
}>) {
  return (
    <TableRow className="hover:bg-transparent">
      <TableCell colSpan={columns} className="py-12 text-center">
        <div className="text-muted-foreground flex flex-col items-center gap-3">
          {icon ?? <InboxIcon className="size-6 opacity-60" aria-hidden />}
          <span className="text-sm">{message}</span>
          {action}
        </div>
      </TableCell>
    </TableRow>
  )
}

/**
 * Error row shown when a list fails to load — distinct from the empty
 * "No results." row, with a retry action.
 */
export function ListTableErrorRow({
  columns,
  onRetry,
  message = "We couldn't load this list.",
  retryLabel = "Retry",
}: Readonly<{
  columns: number
  onRetry: () => void
  message?: string
  retryLabel?: string
}>) {
  return (
    <TableRow className="hover:bg-transparent">
      <TableCell colSpan={columns} className="py-8 text-center">
        <div className="text-muted-foreground flex flex-col items-center gap-3">
          <AlertCircleIcon className="text-destructive size-5" aria-hidden />
          <span className="text-sm">{message}</span>
          <Button type="button" variant="outline" size="sm" onClick={onRetry}>
            {retryLabel}
          </Button>
        </div>
      </TableCell>
    </TableRow>
  )
}
