"use client"

import type { ReactNode } from "react"
import {
  CheckCircle2,
  Circle,
  Loader2,
  PauseCircle,
  XCircle,
} from "lucide-react"
import { cn } from "@/lib/core/utils"
import { formatBallastProjectListPipelineStatus } from "@/lib/ballast/format-project-list-pipeline-status"
import {
  pipelineStatusTone,
  toneForegroundClass,
} from "@/lib/ballast/pipeline-status-tone"

type Props = {
  status: string | null | undefined
}

/**
 * Pipeline status for one grid row: icon + label. Colors come from the shared
 * status-tone tokens so a status looks identical here and in the timeline.
 */
export function BallastProjectListPipelineCell({ status }: Props) {
  const label = formatBallastProjectListPipelineStatus(status)
  const raw = status?.trim() ?? ""
  const low = raw.toLowerCase()

  if (!raw) {
    return (
      <span className="text-muted-foreground" title={label}>
        {label}
      </span>
    )
  }

  const tone = toneForegroundClass(pipelineStatusTone(low))

  const row = (icon: ReactNode) => (
    <span
      className={cn("inline-flex items-center gap-1.5", tone)}
      title={label}
    >
      {icon}
      <span className="font-medium">{label}</span>
    </span>
  )

  switch (low) {
    case "running":
      return row(
        <Loader2 className="size-4 shrink-0 animate-spin" aria-hidden />
      )
    case "failed":
      return row(<XCircle className="size-4 shrink-0" aria-hidden />)
    case "paused":
      return row(<PauseCircle className="size-4 shrink-0" aria-hidden />)
    case "completed":
      return row(<CheckCircle2 className="size-4 shrink-0" aria-hidden />)
    case "idle":
      return row(<Circle className="size-4 shrink-0" aria-hidden />)
    default:
      return (
        <span className="text-muted-foreground" title={label}>
          {label}
        </span>
      )
  }
}
