"use client"

import { useMemo } from "react"
import { useTheme } from "next-themes"
import Link from "next/link"
import { logout } from "@/lib/api/auth"
import {
  getAccessToken,
  getEmailAndNameFromToken,
} from "@/lib/auth/token-storage"
import { UserAvatar } from "./user-avatar"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import {
  CheckIcon,
  ChevronDownIcon,
  LogOutIcon,
  MoonIcon,
  SunIcon,
} from "lucide-react"

export type UserMenuProps = Readonly<{
  email?: string | null
  name?: string | null
  align?: "start" | "center" | "end"
  className?: string
}>

export function UserMenu({
  email,
  name,
  align = "end",
  className,
}: UserMenuProps) {
  const { setTheme, theme } = useTheme()

  const fromToken = useMemo(() => {
    if (email != null && name != null) return null
    const token = getAccessToken()
    return token ? getEmailAndNameFromToken() : null
  }, [email, name])

  const resolvedEmail = email ?? fromToken?.email ?? null
  const resolvedName = name ?? fromToken?.name ?? null

  async function handleLogout() {
    await logout()
    globalThis.window.location.href = "/login"
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" className={className} aria-label="Account menu">
          <UserAvatar email={resolvedEmail} name={resolvedName} size="sm" />
          <ChevronDownIcon className="ml-1 size-4 shrink-0 opacity-70" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align={align} className="w-56">
        <DropdownMenuLabel className="font-normal">
          <div className="flex flex-col gap-0.5">
            <p className="text-sm font-medium">
              {resolvedName?.trim() || resolvedEmail || "Account"}
            </p>
            {resolvedName?.trim() && resolvedEmail ? (
              <p className="text-muted-foreground text-xs">{resolvedEmail}</p>
            ) : null}
          </div>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link href="/profile">Profile</Link>
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuSub>
          <DropdownMenuSubTrigger>
            <SunIcon className="mr-2 size-4 dark:hidden" />
            <MoonIcon className="mr-2 hidden size-4 dark:block" />
            Theme
          </DropdownMenuSubTrigger>
          <DropdownMenuSubContent>
            {(
              [
                { value: "light", label: "Light" },
                { value: "dark", label: "Dark" },
                { value: "system", label: "System" },
              ] as const
            ).map((option) => (
              <DropdownMenuItem
                key={option.value}
                onClick={() => setTheme(option.value)}
                className="justify-between"
              >
                {option.label}
                {theme === option.value ? (
                  <CheckIcon className="size-4 shrink-0" aria-hidden />
                ) : null}
              </DropdownMenuItem>
            ))}
          </DropdownMenuSubContent>
        </DropdownMenuSub>
        <DropdownMenuSeparator />
        <DropdownMenuItem variant="destructive" onClick={handleLogout}>
          <LogOutIcon className="mr-2 size-4" />
          Log out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
