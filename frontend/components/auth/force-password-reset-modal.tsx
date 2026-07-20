"use client"

import { useCallback, useEffect, useState, useSyncExternalStore } from "react"
import { Loader2Icon } from "lucide-react"

import { Button } from "@/components/ui/button"
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { changePassword, getCurrentUser } from "@/lib/api/profile"
import { getUserIdFromToken } from "@/lib/auth/token-storage"
import {
  getRequiresPasswordReset,
  setRequiresPasswordReset,
  subscribePasswordReset,
} from "@/lib/api/account/password-reset-state"

/**
 * Force-password-reset blocking modal. Mounts whenever the backend signals
 * `requiresPasswordReset = true` and refuses to dismiss until the user submits
 * a new password the backend accepts (it clears MustResetPassword on success).
 *
 * On mount (no flag set — e.g. a page refresh cleared the in-memory flag) it
 * pings GET /v1/ballast/users/me once so the gate can't be bypassed.
 */
export function ForcePasswordResetModal() {
  const open = useSyncExternalStore(
    subscribePasswordReset,
    getRequiresPasswordReset,
    () => false
  )

  useEffect(() => {
    if (open) return
    let cancelled = false
    void getCurrentUser().then((result) => {
      if (cancelled) return
      if (result.success && result.data?.mustResetPassword === true) {
        setRequiresPasswordReset(true)
      }
    })
    return () => {
      cancelled = true
    }
  }, [open])

  const [newPassword, setNewPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [submitting, setSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  const handleSubmit = useCallback(async () => {
    setErrorMessage(null)
    if (!newPassword || !confirmPassword) {
      setErrorMessage("Please fill in both fields.")
      return
    }
    if (newPassword !== confirmPassword) {
      setErrorMessage("Passwords do not match.")
      return
    }
    const userId = getUserIdFromToken()
    if (!userId) {
      setErrorMessage("Something went wrong. Please try again.")
      return
    }
    setSubmitting(true)
    const result = await changePassword(userId, { newPassword })
    setSubmitting(false)
    if (result.success) {
      setRequiresPasswordReset(false)
      setNewPassword("")
      setConfirmPassword("")
      return
    }
    setErrorMessage(result.messages?.[0] ?? "Could not change password.")
  }, [newPassword, confirmPassword])

  if (!open) return null

  return (
    <Dialog open onOpenChange={() => undefined}>
      <DialogContent
        showCloseButton={false}
        onEscapeKeyDown={(e) => e.preventDefault()}
        onPointerDownOutside={(e) => e.preventDefault()}
        onInteractOutside={(e) => e.preventDefault()}
        data-testid="force-password-reset-modal"
      >
        <DialogHeader>
          <DialogTitle>Update your password</DialogTitle>
          <DialogDescription>
            You must set a new password before you can continue.
          </DialogDescription>
        </DialogHeader>
        <div className="grid gap-3">
          <div className="grid gap-1.5">
            <Label htmlFor="force-new-password">New password</Label>
            <Input
              id="force-new-password"
              type="password"
              autoComplete="new-password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              disabled={submitting}
              data-testid="force-password-reset-new"
            />
          </div>
          <div className="grid gap-1.5">
            <Label htmlFor="force-confirm-password">Confirm password</Label>
            <Input
              id="force-confirm-password"
              type="password"
              autoComplete="new-password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              disabled={submitting}
              data-testid="force-password-reset-confirm"
            />
          </div>
        </div>
        {errorMessage ? (
          <p
            className="text-destructive text-sm"
            role="alert"
            data-testid="force-password-reset-error"
          >
            {errorMessage}
          </p>
        ) : null}
        <DialogFooter>
          <Button
            type="button"
            onClick={handleSubmit}
            disabled={submitting}
            data-testid="force-password-reset-submit"
          >
            {submitting ? (
              <Loader2Icon className="animate-spin" aria-hidden />
            ) : null}
            {submitting ? "Saving…" : "Save password"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
