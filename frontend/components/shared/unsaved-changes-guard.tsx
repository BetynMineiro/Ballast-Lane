"use client"

import { useEffect, useRef, useState } from "react"
import { useRouter } from "next/navigation"
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog"

type PendingNavigation = { kind: "anchor" | "back"; run: () => void }

/**
 * Guards against losing unsaved form edits. While `when` is true it:
 *  - warns on browser tab close / refresh / external navigation (beforeunload),
 *  - intercepts clicks on internal links (nav bar, back link, logo, menu),
 *  - intercepts the browser Back button (history sentinel),
 * showing a "Discard changes?" dialog. Confirming proceeds with the navigation;
 * dismissing keeps the user on the form.
 *
 * The explicit Cancel button keeps its own discard dialog — this covers the
 * "leave" paths that would otherwise drop edits silently.
 */
export function UnsavedChangesGuard({
  when,
  title = "Discard changes?",
  description = "You have unsaved changes. If you leave now, they will be lost.",
  discardLabel = "Discard changes",
  keepLabel = "Keep editing",
}: Readonly<{
  when: boolean
  title?: string
  description?: string
  discardLabel?: string
  keepLabel?: string
}>) {
  const router = useRouter()
  const [open, setOpen] = useState(false)
  const pendingRef = useRef<PendingNavigation | null>(null)
  const whenRef = useRef(when)
  const bypassPopRef = useRef(false)

  useEffect(() => {
    whenRef.current = when
  }, [when])

  // Browser tab close / refresh / external navigation.
  useEffect(() => {
    if (!when) return
    const handler = (event: BeforeUnloadEvent) => {
      event.preventDefault()
      event.returnValue = ""
    }
    window.addEventListener("beforeunload", handler)
    return () => window.removeEventListener("beforeunload", handler)
  }, [when])

  // Internal link clicks (nav bar, back link, logo, account menu, etc.).
  useEffect(() => {
    if (!when) return
    const onClick = (event: MouseEvent) => {
      if (
        event.defaultPrevented ||
        event.button !== 0 ||
        event.metaKey ||
        event.ctrlKey ||
        event.shiftKey ||
        event.altKey
      ) {
        return
      }
      const anchor = (event.target as HTMLElement | null)?.closest?.("a")
      if (!anchor) return
      const href = anchor.getAttribute("href")
      if (!href || href.startsWith("#") || anchor.target === "_blank") return

      let url: URL
      try {
        url = new URL(href, window.location.href)
      } catch {
        return
      }
      if (url.origin !== window.location.origin) return
      // Same page (e.g. in-page anchor) — let it through.
      if (
        url.pathname === window.location.pathname &&
        url.search === window.location.search
      ) {
        return
      }

      event.preventDefault()
      event.stopPropagation()
      pendingRef.current = {
        kind: "anchor",
        run: () => router.push(url.pathname + url.search + url.hash),
      }
      setOpen(true)
    }
    document.addEventListener("click", onClick, true)
    return () => document.removeEventListener("click", onClick, true)
  }, [when, router])

  // Browser Back / Forward button.
  useEffect(() => {
    if (!when) return
    window.history.pushState({ __unsavedGuard: true }, "")
    const onPop = () => {
      if (bypassPopRef.current) {
        bypassPopRef.current = false
        return
      }
      if (!whenRef.current) return
      pendingRef.current = {
        kind: "back",
        run: () => {
          bypassPopRef.current = true
          window.history.back()
        },
      }
      setOpen(true)
    }
    window.addEventListener("popstate", onPop)
    return () => window.removeEventListener("popstate", onPop)
  }, [when])

  const keep = () => {
    const pending = pendingRef.current
    pendingRef.current = null
    setOpen(false)
    // Re-arm the Back sentinel so a subsequent Back is caught again.
    if (pending?.kind === "back") {
      window.history.pushState({ __unsavedGuard: true }, "")
    }
  }

  const discard = () => {
    const pending = pendingRef.current
    pendingRef.current = null
    setOpen(false)
    pending?.run()
  }

  return (
    <AlertDialog
      open={open}
      onOpenChange={(next) => {
        if (!next) keep()
      }}
    >
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{title}</AlertDialogTitle>
          <AlertDialogDescription>{description}</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel onClick={keep}>{keepLabel}</AlertDialogCancel>
          <AlertDialogAction onClick={discard}>
            {discardLabel}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
