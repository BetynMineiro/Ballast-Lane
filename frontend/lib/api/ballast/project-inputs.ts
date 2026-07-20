import { ballastDel, ballastGet, ballastPost } from "@/lib/api/client"
import { readBallastApiResultJson } from "@/lib/api/ballast/parse-ballast-result"
import { reportRequestError } from "@/lib/api/request-status/request-status"

export type BallastProjectInputDocumentItemDto = {
  id: string
  originalFileName: string
  contentType: string
  sizeBytes: number
  uploadedAtUtc: string
}

type BallastProjectInputUploadItemResult = {
  fileName: string
  success: boolean
  errorMessage: string | null
  document: BallastProjectInputDocumentItemDto | null
}

export type UploadBallastProjectInputsResponse = {
  results: BallastProjectInputUploadItemResult[]
}

type BallastProjectInputDownloadDto = {
  downloadUrl: string
}

export async function listBallastProjectInputs(
  projectId: string
): Promise<BallastProjectInputDocumentItemDto[]> {
  const res = await ballastGet(`/v1/ballast/projects/${projectId}/inputs`)
  const json =
    await readBallastApiResultJson<BallastProjectInputDocumentItemDto[]>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to list inputs"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export async function uploadBallastProjectInputs(
  projectId: string,
  files: File[]
): Promise<UploadBallastProjectInputsResponse> {
  const form = new FormData()
  for (const f of files) {
    form.append("files", f)
  }
  const res = await ballastPost(
    `/v1/ballast/projects/${projectId}/inputs`,
    form
  )
  const json =
    await readBallastApiResultJson<UploadBallastProjectInputsResponse>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to upload"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data
}

export async function deleteBallastProjectInput(
  projectId: string,
  documentId: string
): Promise<void> {
  const res = await ballastDel(
    `/v1/ballast/projects/${projectId}/inputs/${documentId}`
  )
  const json = await readBallastApiResultJson<boolean>(res)
  if (!res.ok || !json.success) {
    const message =
      json.messages?.join(", ") || `HTTP ${res.status}` || "Failed to delete"
    reportRequestError(message)
    throw new Error(message)
  }
}

export async function getBallastProjectInputDownloadUrl(
  projectId: string,
  documentId: string
): Promise<string> {
  const res = await ballastGet(
    `/v1/ballast/projects/${projectId}/inputs/${documentId}/download`
  )
  const json =
    await readBallastApiResultJson<BallastProjectInputDownloadDto>(res)
  if (!res.ok || !json.success || json.data == null) {
    const message =
      json.messages?.join(", ") ||
      `HTTP ${res.status}` ||
      "Failed to get download URL"
    reportRequestError(message)
    throw new Error(message)
  }
  return json.data.downloadUrl
}
