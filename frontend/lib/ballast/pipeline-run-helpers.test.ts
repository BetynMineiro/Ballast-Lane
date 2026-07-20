import { describe, expect, it } from "vitest"
import {
  ballastPipelineStatusAllowsContinue,
  ballastPipelineStatusAllowsFullRun,
  ballastPipelineStatusAllowsInteractiveActions,
} from "./pipeline-run-helpers"

describe("pipeline-run-helpers", () => {
  it("detects paused for interactive actions and continue", () => {
    expect(ballastPipelineStatusAllowsInteractiveActions("Paused")).toBe(true)
    expect(ballastPipelineStatusAllowsInteractiveActions("Failed")).toBe(true)
    expect(ballastPipelineStatusAllowsInteractiveActions("Completed")).toBe(
      true
    )
    expect(ballastPipelineStatusAllowsContinue("Paused")).toBe(true)
    expect(ballastPipelineStatusAllowsInteractiveActions("Idle")).toBe(false)
  })

  it("allows full run for idle, failed, and completed (restart)", () => {
    expect(ballastPipelineStatusAllowsFullRun("Idle")).toBe(true)
    expect(ballastPipelineStatusAllowsFullRun("Failed")).toBe(true)
    expect(ballastPipelineStatusAllowsFullRun("Completed")).toBe(true)
    expect(ballastPipelineStatusAllowsFullRun("Running")).toBe(false)
  })

  it("trims status strings (whitespace-insensitive)", () => {
    expect(ballastPipelineStatusAllowsContinue("  paused  ")).toBe(true)
    expect(ballastPipelineStatusAllowsFullRun("  idle  ")).toBe(true)
    expect(ballastPipelineStatusAllowsInteractiveActions(" completed ")).toBe(
      true
    )
  })

  it("rejects continue when not paused", () => {
    expect(ballastPipelineStatusAllowsContinue("Running")).toBe(false)
    expect(ballastPipelineStatusAllowsContinue("Idle")).toBe(false)
    expect(ballastPipelineStatusAllowsContinue("Completed")).toBe(false)
  })
})
