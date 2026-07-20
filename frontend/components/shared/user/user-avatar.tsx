"use client"

import md5 from "md5"
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar"

const GRAVATAR_BASE = "https://www.gravatar.com/avatar"

function getGravatarUrl(email: string, size = 80): string {
  const hash = md5(email.trim().toLowerCase())
  return `${GRAVATAR_BASE}/${hash}?s=${size}&d=mp`
}

function getInitials(name?: string | null, email?: string | null): string {
  if (name?.trim()) {
    const parts = name.trim().split(/\s+/)
    if (parts.length >= 2) {
      const first = parts[0][0]
      const last = parts.at(-1)?.[0] ?? ""
      return (first + last).toUpperCase().slice(0, 2)
    }
    return name.trim().slice(0, 2).toUpperCase()
  }
  if (email?.trim()) {
    const local = email.split("@")[0]
    return (local?.slice(0, 2) ?? "?").toUpperCase()
  }
  return "?"
}

export type UserAvatarProps = Readonly<{
  /** Email for Gravatar (when useGravatar is true). */
  email?: string | null
  /** Name for initials fallback (e.g. "John Doe" → "JD"). */
  name?: string | null
  /** Gravatar fallback. Default `true` — Ballast has no avatar upload. */
  useGravatar?: boolean
  /** Size: "default" (32px), "sm" (24px), "lg" (40px). */
  size?: "default" | "sm" | "lg"
  className?: string
}>

/**
 * User avatar: Gravatar(email) (when enabled) → initials.
 * Gravatar is ON by default because Ballast has no avatar upload.
 */
export function UserAvatar({
  email,
  name,
  useGravatar = true,
  size = "default",
  className,
}: UserAvatarProps) {
  const gravatarUrl =
    useGravatar && email?.trim() ? getGravatarUrl(email) : undefined
  const initials = getInitials(name, email)

  return (
    <Avatar size={size} className={className}>
      {gravatarUrl && <AvatarImage src={gravatarUrl} alt="" />}
      <AvatarFallback>{initials}</AvatarFallback>
    </Avatar>
  )
}
