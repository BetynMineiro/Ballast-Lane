/**
 * Email valid enough to enable UI actions (e.g. "Send code" in forgot password).
 */
export function isValidEmailForUi(value: string): boolean {
  const t = value.trim()
  if (t.length === 0) return false
  const at = t.indexOf("@")
  if (at <= 0) return false
  const domain = t.slice(at + 1)
  if (domain.length === 0 || !domain.includes(".")) return false
  return true
}
