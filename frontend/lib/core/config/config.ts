/**
 * Ballast frontend configuration.
 * Reads NEXT_PUBLIC_BALLAST_API_URL (no trailing slash).
 */

export function getBallastBaseUrl(): string {
  return (
    process.env.NEXT_PUBLIC_BALLAST_API_URL?.trim().replace(/\/$/, "") ??
    "https://localhost:7017"
  )
}
