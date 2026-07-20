/**
 * Shared test helper: minimal `Response` stub for Ballast API JSON envelopes.
 */
export function ballastTestJsonResponse(
  body: unknown,
  init: { ok?: boolean; status?: number } = {}
): Response {
  const s = JSON.stringify(body)
  return {
    ok: init.ok ?? true,
    status: init.status ?? 200,
    text: () => Promise.resolve(s),
  } as Response
}
