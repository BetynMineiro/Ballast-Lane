/**
 * UI model for Ballast pipeline timeline.
 *
 * Keep this independent from any mock implementation so the UI can be driven by real API data.
 */

export type PipelineStepUiStatus =
  | "completed"
  | "running"
  | "pending"
  | "waiting"
  | "failed"

export type BallastPipelineStatusDto = {
  versionId: string
  pipelineStatus: string
  currentStepIndex: number
  totalSteps: number
  steps: { stepId: string; status: PipelineStepUiStatus }[]
  error: string | null
  startedAtUtc: string | null
  completedAtUtc: string | null
}
