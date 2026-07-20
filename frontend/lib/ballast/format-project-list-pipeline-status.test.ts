import { describe, expect, it } from "vitest"
import { formatBallastProjectListPipelineStatus } from "./format-project-list-pipeline-status"

describe("formatBallastProjectListPipelineStatus", () => {
  it("returns '—' when status is null", () => {
    expect(formatBallastProjectListPipelineStatus(null)).toBe("—")
  })

  it("returns '—' when status is undefined", () => {
    expect(formatBallastProjectListPipelineStatus(undefined)).toBe("—")
  })

  it("returns '—' when status is empty string", () => {
    expect(formatBallastProjectListPipelineStatus("")).toBe("—")
  })

  it("returns '—' when status is whitespace only", () => {
    expect(formatBallastProjectListPipelineStatus("   ")).toBe("—")
  })

  it("returns 'Idle' for 'Idle' (case-insensitive)", () => {
    expect(formatBallastProjectListPipelineStatus("Idle")).toBe("Idle")
  })

  it("returns 'Idle' for 'IDLE' (uppercase)", () => {
    expect(formatBallastProjectListPipelineStatus("IDLE")).toBe("Idle")
  })

  it("returns 'Running' for 'running'", () => {
    expect(formatBallastProjectListPipelineStatus("running")).toBe("Running")
  })

  it("returns 'Completed' for 'Completed'", () => {
    expect(formatBallastProjectListPipelineStatus("Completed")).toBe(
      "Completed"
    )
  })

  it("returns 'Failed' for 'failed'", () => {
    expect(formatBallastProjectListPipelineStatus("failed")).toBe("Failed")
  })

  it("returns 'Paused' for 'paused'", () => {
    expect(formatBallastProjectListPipelineStatus("paused")).toBe("Paused")
  })

  it("returns trimmed status as-is for unknown status", () => {
    expect(formatBallastProjectListPipelineStatus("  unknown-state  ")).toBe(
      "unknown-state"
    )
  })
})
