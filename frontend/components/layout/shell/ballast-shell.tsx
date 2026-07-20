"use client"

import { useEffect, useState } from "react"
import Link from "next/link"
import { usePathname } from "next/navigation"
import { getRolesFromToken } from "@/lib/auth/token-storage"
import { UserMenu } from "@/components/shared/user/user-menu"
import { cn } from "@/lib/core/utils"

type NavItem = { href: string; label: string; adminOnly?: boolean }

const NAV_ITEMS: NavItem[] = [
  { href: "/ballast", label: "Projects" },
  { href: "/users", label: "Users", adminOnly: true },
  { href: "/roles", label: "Roles", adminOnly: true },
]

export function BallastShell({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const pathname = usePathname()
  const [isAdmin, setIsAdmin] = useState(false)

  useEffect(() => {
    queueMicrotask(() => setIsAdmin(getRolesFromToken().includes("Admin")))
  }, [])

  const items = NAV_ITEMS.filter((item) => !item.adminOnly || isAdmin)

  return (
    <div className="flex min-h-[100dvh] min-h-svh flex-col">
      <header className="bg-background/95 supports-[backdrop-filter]:bg-background/60 sticky top-0 z-40 border-b backdrop-blur">
        <div className="container mx-auto flex h-14 max-w-7xl items-center justify-between px-4">
          <div className="flex items-center gap-6">
            <Link
              href="/ballast"
              className="text-foreground hover:text-foreground/80 text-lg font-semibold tracking-tight"
            >
              Ballast
            </Link>
            <nav className="flex items-center gap-1">
              {items.map((item) => {
                const active =
                  pathname === item.href || pathname.startsWith(`${item.href}/`)
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    className={cn(
                      "focus-visible:ring-ring/50 rounded-md px-3 py-1.5 text-sm font-medium transition-colors outline-none focus-visible:ring-3",
                      active
                        ? "bg-muted text-foreground"
                        : "text-muted-foreground hover:text-foreground"
                    )}
                    aria-current={active ? "page" : undefined}
                  >
                    {item.label}
                  </Link>
                )
              })}
            </nav>
          </div>
          <UserMenu />
        </div>
      </header>
      <div className="flex-1">{children}</div>
    </div>
  )
}
