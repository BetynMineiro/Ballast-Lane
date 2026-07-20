import type { CSSProperties } from "react"
import type {
  PipelineStepUiStatus,
  BallastPipelineStatusDto,
} from "@/lib/ballast/pipeline-ui-model"
import {
  stepStatusTone,
  toneBoxClass,
} from "@/lib/ballast/pipeline-status-tone"
import {
  PIPELINE_CONNECTOR_PX,
  PIPELINE_MAX_COLUMNS,
  PIPELINE_MIN_CARD_PX,
  PIPELINE_MIN_COLUMNS,
} from "@/components/features/ballast/pipeline-timeline/pipeline-timeline-constants"

export function computePipelineColumns(containerWidthPx: number): number {
  if (!Number.isFinite(containerWidthPx) || containerWidthPx <= 0) {
    return 5
  }
  for (let n = PIPELINE_MAX_COLUMNS; n >= PIPELINE_MIN_COLUMNS; n--) {
    const total = n * PIPELINE_MIN_CARD_PX + (n - 1) * PIPELINE_CONNECTOR_PX
    if (total <= containerWidthPx) {
      return n
    }
  }
  return PIPELINE_MIN_COLUMNS
}

/** Same width every card would have in a full row (avoids last row stretching). */
export function pipelineCardFlexStyle(columns: number): CSSProperties {
  const c = Math.max(
    PIPELINE_MIN_COLUMNS,
    Math.min(PIPELINE_MAX_COLUMNS, columns)
  )
  if (c <= 1) {
    return { flex: "0 0 100%" }
  }
  const basis = `calc((100% - ${(c - 1) * PIPELINE_CONNECTOR_PX}px) / ${c})`
  return { flex: `0 0 ${basis}` }
}

export function chunkStepsWithStartIndex(
  steps: BallastPipelineStatusDto["steps"],
  columns: number
): { steps: BallastPipelineStatusDto["steps"]; startIndex: number }[] {
  const c = Math.max(
    PIPELINE_MIN_COLUMNS,
    Math.min(PIPELINE_MAX_COLUMNS, columns)
  )
  const out: {
    steps: BallastPipelineStatusDto["steps"]
    startIndex: number
  }[] = []
  for (let i = 0; i < steps.length; i += c) {
    out.push({
      steps: steps.slice(i, i + c),
      startIndex: i,
    })
  }
  return out
}

export function statusBadgeVariant(
  status: string
): "default" | "secondary" | "destructive" | "outline" {
  const s = status.toLowerCase()
  if (s === "completed") return "default"
  if (s === "failed") return "destructive"
  if (s === "running") return "secondary"
  if (s === "paused") return "outline"
  return "secondary"
}

export function stepBoxTone(status: PipelineStepUiStatus): string {
  return toneBoxClass(stepStatusTone(status))
}
