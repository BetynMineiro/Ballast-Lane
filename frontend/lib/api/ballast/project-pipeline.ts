import { ballastGet, ballastPost } from "@/lib/api/client"
import { reportRequestError } from "@/lib/api/request-status/request-status"
import { readBallastApiResultJson } from "@/lib/api/ballast/parse-ballast-result"

type BallastPipelineStepStatusDto = {
  stepId: string
  status: string
}

export type BallastPipelineRunStatusDto = {
  versionId: string
  pipelineStatus: string
  currentStepIndex: number
  totalSteps: number
  steps: BallastPipelineStepStatusDto[]
  error: string | null
  startedAtUtc: string | null
  completedAtUtc: string | null
}

export type BallastPipelineArtifactDto = {
  artifactType: string
  contentJson: string
  createdByAgent: string | null
  createdAtUtc: string
}

export type BallastPipelineVersionFileDto = {
  id: string
  fileType: string
  storageObjectPath: string
  originalFileName: string | null
  downloadUrl: string | null
  createdAtUtc: string
}

export type RunPipelineResponseDto = {
  versionId: string
  pipelineStatus: string
  currentStepIndex: number
  totalSteps: number
}

export type RunPipelineRequestBody = {
  interactiveSteps?: boolean
}

async function parsePipelineMutationResult(
  res: Response
): Promise<RunPipelineResponseDto> {
  const json = await readBallastApiResultJson<RunPipelineResponseDto>(res)
  if (!json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Pipeline action failed"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export async function runBallastPipeline(
  projectId: string,
  versionId: string,
  body: RunPipelineRequestBody | null = null
): Promise<RunPipelineResponseDto> {
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/run`,
    body ?? {}
  )
  return parsePipelineMutationResult(res)
}

export async function continueBallastPipeline(
  projectId: string,
  versionId: string
): Promise<RunPipelineResponseDto> {
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/continue`
  )
  return parsePipelineMutationResult(res)
}

export async function retryBallastPipelineStep(
  projectId: string,
  versionId: string,
  stepIndex: number
): Promise<RunPipelineResponseDto> {
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/steps/retry`,
    { stepIndex }
  )
  return parsePipelineMutationResult(res)
}

export async function rewindBallastPipelineToStep(
  projectId: string,
  versionId: string,
  targetStepIndex: number
): Promise<RunPipelineResponseDto> {
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/pipeline/steps/rewind`,
    { targetStepIndex }
  )
  return parsePipelineMutationResult(res)
}

export async function listBallastPipelineArtifacts(
  projectId: string,
  versionId: string
): Promise<BallastPipelineArtifactDto[]> {
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/artifacts`
  )
  const json = await readBallastApiResultJson<BallastPipelineArtifactDto[]>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to list pipeline artifacts"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

/**
 * Uploads an input document for a specific artifact version (MAF file-agent input).
 */
export async function uploadBallastPipelineVersionInput(
  projectId: string,
  versionId: string,
  file: File
): Promise<BallastPipelineVersionFileDto> {
  const form = new FormData()
  form.append("file", file)
  const q = new URLSearchParams()
  q.set("versionId", versionId)
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/upload?${q.toString()}`,
    form
  )
  const json =
    await readBallastApiResultJson<BallastPipelineVersionFileDto>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to upload pipeline input"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export async function getBallastPipelineRunStatus(
  projectId: string,
  versionId: string
): Promise<BallastPipelineRunStatusDto> {
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/status`
  )
  const json = await readBallastApiResultJson<BallastPipelineRunStatusDto>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to load pipeline status"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export async function getBallastPipelineArtifact(
  projectId: string,
  versionId: string,
  artifactType: string
): Promise<BallastPipelineArtifactDto> {
  const encoded = encodeURIComponent(artifactType)
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/artifacts/${encoded}`
  )
  const json = await readBallastApiResultJson<BallastPipelineArtifactDto>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to load pipeline artifact"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

/** Server-side file read (JSON body with text). Avoids CORS on GCS signed GET from the browser. */
export async function getBallastPipelineVersionFileText(
  projectId: string,
  versionId: string,
  fileId: string
): Promise<string> {
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/files/${encodeURIComponent(fileId)}/content`
  )
  const json = await readBallastApiResultJson<{ text: string }>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to load pipeline file content"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data.text
}

export async function listBallastPipelineVersionFiles(
  projectId: string,
  versionId: string
): Promise<BallastPipelineVersionFileDto[]> {
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/versions/${versionId}/files`
  )
  const json =
    await readBallastApiResultJson<BallastPipelineVersionFileDto[]>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to list pipeline version files"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}
