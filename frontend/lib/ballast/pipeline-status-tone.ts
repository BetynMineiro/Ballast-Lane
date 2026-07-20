import type { PipelineStepUiStatus } from "@/lib/ballast/pipeline-ui-model"

/**
 * Single source of truth for pipeline status colors.
 *
 * All statuses (timeline step statuses AND project-list pipeline statuses) map
 * to one of these semantic tones, which resolve to design tokens — so "running"
 * and "failed" look identical everywhere instead of drifting between raw
 * blue/red in one place and primary/destructive in another.
 */
export type PipelineTone =
  | "success"
  | "running"
  | "warning"
  | "error"
  | "neutral"

const TONE_BOX: Record<PipelineTone, string> = {
  success: "border-success/35 bg-success/[0.07]",
  running: "border-primary/50 bg-primary/[0.06] ring-1 ring-primary/20",
  warning: "border-warning/45 bg-warning/[0.09]",
  error: "border-destructive/45 bg-destructive/[0.06]",
  neutral: "border-border bg-muted/40",
}

const TONE_FG: Record<PipelineTone, string> = {
  success: "text-success",
  running: "text-primary",
  warning: "text-warning",
  error: "text-destructive",
  neutral: "text-muted-foreground",
}

/** Timeline step status (completed|running|pending|waiting|failed) → tone. */
export function stepStatusTone(status: PipelineStepUiStatus): PipelineTone {
  switch (status) {
    case "completed":
      return "success"
    case "running":
      return "running"
    case "failed":
      return "error"
    case "waiting":
      return "warning"
    case "pending":
    default:
      return "neutral"
  }
}

/** Project-list pipeline status label (running|failed|paused|completed|idle) → tone. */
export function pipelineStatusTone(status: string): PipelineTone {
  switch (status.trim().toLowerCase()) {
    case "completed":
      return "success"
    case "running":
      return "running"
    case "failed":
      return "error"
    case "paused":
    case "waiting":
      return "warning"
    default:
      return "neutral"
  }
}

/** Border + background classes for a card/box carrying a tone. */
export const toneBoxClass = (tone: PipelineTone): string => TONE_BOX[tone]

/** Foreground (icon/label text) class for a tone. */
export const toneForegroundClass = (tone: PipelineTone): string => TONE_FG[tone]
