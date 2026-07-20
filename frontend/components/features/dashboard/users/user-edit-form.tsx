"use client"

import { useCallback, useMemo, useRef, useState } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useBackToList } from "@/lib/navigation/use-back-to-list"
import { toast } from "sonner"
import {
  BanIcon,
  KeyRoundIcon,
  Loader2Icon,
  LockIcon,
  RotateCcwIcon,
  UnlockIcon,
  UserRoundXIcon,
} from "lucide-react"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Switch } from "@/components/ui/switch"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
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
import { UnsavedChangesGuard } from "@/components/shared/unsaved-changes-guard"
import { updateUser } from "@/lib/api/profile"
import type { UpdateUserPayload, UserDto } from "@/lib/api/types"
import {
  deleteUser,
  getUser,
  restoreUser,
  resumeSuspension,
  sendPasswordReset,
  suspendUser,
  unlockUser,
} from "@/lib/api/users"
import { getUserIdFromToken } from "@/lib/auth/token-storage"
import { useUserEditLoad, useUserEditRoleItems } from "./user-edit-form-hooks"

async function reloadUserOrFallback(
  userId: string,
  applyLoaded: (data: UserDto) => void,
  fallback: () => void
): Promise<void> {
  try {
    applyLoaded(await getUser(userId))
  } catch {
    fallback()
  }
}

type InitialSnapshot = {
  userName: string
  phoneNumber: string
  roles: string[]
}

type UserEditStatusBannersProps = Readonly<{
  isActive: boolean
  isAdminSuspended: boolean
  isLocked: boolean
  mustResetPassword: boolean
  isRestoring: boolean
  isResumingSuspension: boolean
  isUnlocking: boolean
  showAdminActions: boolean
  onRestoreClick: () => void
  onResumeSuspensionClick: () => void
  onUnlockClick: () => void
}>

const bannerActionsClass = (showAdminActions: boolean) =>
  showAdminActions
    ? "flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between"
    : undefined

function UserEditStatusBanners({
  isActive,
  isAdminSuspended,
  isLocked,
  mustResetPassword,
  isRestoring,
  isResumingSuspension,
  isUnlocking,
  showAdminActions,
  onRestoreClick,
  onResumeSuspensionClick,
  onUnlockClick,
}: UserEditStatusBannersProps) {
  return (
    <>
      {isActive === false ? (
        <Alert className="text-foreground border-warning/50 bg-warning/10">
          <RotateCcwIcon className="text-warning size-4" aria-hidden />
          <AlertTitle>User is inactive</AlertTitle>
          <AlertDescription className={bannerActionsClass(showAdminActions)}>
            <span>This user has been deactivated and cannot sign in.</span>
            {showAdminActions ? (
              <Button
                type="button"
                variant="default"
                size="sm"
                className="shrink-0"
                disabled={isRestoring}
                onClick={onRestoreClick}
              >
                <RotateCcwIcon className="mr-2 size-4" aria-hidden />
                Restore
              </Button>
            ) : null}
          </AlertDescription>
        </Alert>
      ) : null}
      {isActive && isAdminSuspended ? (
        <Alert className="border-destructive/40 bg-destructive/5 text-foreground dark:border-destructive/30">
          <BanIcon className="text-destructive size-4" aria-hidden />
          <AlertTitle>User is suspended</AlertTitle>
          <AlertDescription className={bannerActionsClass(showAdminActions)}>
            <span>This user is suspended and cannot sign in.</span>
            {showAdminActions ? (
              <Button
                type="button"
                variant="default"
                size="sm"
                className="shrink-0"
                disabled={isResumingSuspension}
                onClick={onResumeSuspensionClick}
              >
                <RotateCcwIcon className="mr-2 size-4" aria-hidden />
                Resume
              </Button>
            ) : null}
          </AlertDescription>
        </Alert>
      ) : null}
      {isActive && isLocked ? (
        <Alert className="text-foreground border-warning/50 bg-warning/10">
          <LockIcon className="text-warning size-4" aria-hidden />
          <AlertTitle>User is locked</AlertTitle>
          <AlertDescription className={bannerActionsClass(showAdminActions)}>
            <span>Too many failed sign-in attempts locked this account.</span>
            {showAdminActions ? (
              <Button
                type="button"
                variant="default"
                size="sm"
                className="shrink-0"
                disabled={isUnlocking}
                onClick={onUnlockClick}
              >
                <UnlockIcon className="mr-2 size-4" aria-hidden />
                Unlock
              </Button>
            ) : null}
          </AlertDescription>
        </Alert>
      ) : null}
      {isActive && mustResetPassword ? (
        <Alert className="text-foreground border-warning/50 bg-warning/10">
          <LockIcon className="text-warning size-4" aria-hidden />
          <AlertTitle>Password reset required</AlertTitle>
          <AlertDescription>
            This user must set a new password on next sign-in.
          </AlertDescription>
        </Alert>
      ) : null}
    </>
  )
}

type UserEditFormDialogsProps = Readonly<{
  onLeaveUsers: () => void
  cancelDialogOpen: boolean
  setCancelDialogOpen: (open: boolean) => void
  cancelBusy: boolean
  submitDialogOpen: boolean
  setSubmitDialogOpen: (open: boolean) => void
  onClearPendingSubmit: () => void
  onConfirmUpdate: () => void
  forgotPasswordDialogOpen: boolean
  setForgotPasswordDialogOpen: (open: boolean) => void
  email: string
  isSendingForgotPassword: boolean
  onSendForgotPassword: () => void
  resumeSuspensionDialogOpen: boolean
  setResumeSuspensionDialogOpen: (open: boolean) => void
  isResumingSuspension: boolean
  onResumeSuspension: () => void
  suspendDialogOpen: boolean
  setSuspendDialogOpen: (open: boolean) => void
  isSuspending: boolean
  onSuspend: () => void
  unlockDialogOpen: boolean
  setUnlockDialogOpen: (open: boolean) => void
  isUnlocking: boolean
  onUnlock: () => void
  restoreDialogOpen: boolean
  setRestoreDialogOpen: (open: boolean) => void
  isRestoring: boolean
  onRestore: () => void
  deactivateDialogOpen: boolean
  setDeactivateDialogOpen: (open: boolean) => void
  isDeactivating: boolean
  onDeactivate: () => void
}>

function UserEditFormDialogs({
  onLeaveUsers,
  cancelDialogOpen,
  setCancelDialogOpen,
  cancelBusy,
  submitDialogOpen,
  setSubmitDialogOpen,
  onClearPendingSubmit,
  onConfirmUpdate,
  forgotPasswordDialogOpen,
  setForgotPasswordDialogOpen,
  email,
  isSendingForgotPassword,
  onSendForgotPassword,
  resumeSuspensionDialogOpen,
  setResumeSuspensionDialogOpen,
  isResumingSuspension,
  onResumeSuspension,
  suspendDialogOpen,
  setSuspendDialogOpen,
  isSuspending,
  onSuspend,
  unlockDialogOpen,
  setUnlockDialogOpen,
  isUnlocking,
  onUnlock,
  restoreDialogOpen,
  setRestoreDialogOpen,
  isRestoring,
  onRestore,
  deactivateDialogOpen,
  setDeactivateDialogOpen,
  isDeactivating,
  onDeactivate,
}: UserEditFormDialogsProps) {
  return (
    <>
      <AlertDialog open={cancelDialogOpen} onOpenChange={setCancelDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Discard changes?</AlertDialogTitle>
            <AlertDialogDescription>
              Any information you changed will be lost.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={cancelBusy}>
              Keep editing
            </AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={cancelBusy}
              onClick={onLeaveUsers}
            >
              Leave
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog open={submitDialogOpen} onOpenChange={setSubmitDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Save changes?</AlertDialogTitle>
            <AlertDialogDescription>
              The user record will be updated.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel
              disabled={cancelBusy}
              onClick={onClearPendingSubmit}
            >
              Back
            </AlertDialogCancel>
            <AlertDialogAction disabled={cancelBusy} onClick={onConfirmUpdate}>
              Save
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog
        open={forgotPasswordDialogOpen}
        onOpenChange={setForgotPasswordDialogOpen}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Send a password reset?</AlertDialogTitle>
            <AlertDialogDescription>
              A reset code will be sent to {email.trim() || "—"}.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isSendingForgotPassword}>
              Back
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={isSendingForgotPassword}
              onClick={(e) => {
                e.preventDefault()
                onSendForgotPassword()
              }}
            >
              {isSendingForgotPassword ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Sending…
                </>
              ) : (
                "Send"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog
        open={resumeSuspensionDialogOpen}
        onOpenChange={setResumeSuspensionDialogOpen}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Resume this account?</AlertDialogTitle>
            <AlertDialogDescription>
              The admin suspension will be cleared.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isResumingSuspension}>
              Back
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={isResumingSuspension}
              onClick={(e) => {
                e.preventDefault()
                onResumeSuspension()
              }}
            >
              {isResumingSuspension ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Resuming…
                </>
              ) : (
                "Resume"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog open={suspendDialogOpen} onOpenChange={setSuspendDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Suspend this user?</AlertDialogTitle>
            <AlertDialogDescription>
              The user will be blocked from signing in until resumed.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isSuspending}>Back</AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={isSuspending}
              onClick={(e) => {
                e.preventDefault()
                onSuspend()
              }}
            >
              {isSuspending ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Suspending…
                </>
              ) : (
                "Suspend"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog open={unlockDialogOpen} onOpenChange={setUnlockDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Unlock this user?</AlertDialogTitle>
            <AlertDialogDescription>
              This clears the failed-login lockout.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isUnlocking}>Cancel</AlertDialogCancel>
            <AlertDialogAction
              disabled={isUnlocking}
              onClick={(e) => {
                e.preventDefault()
                onUnlock()
              }}
            >
              {isUnlocking ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Unlocking…
                </>
              ) : (
                "Unlock"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog open={restoreDialogOpen} onOpenChange={setRestoreDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Restore this user?</AlertDialogTitle>
            <AlertDialogDescription>
              The user will be reactivated and able to sign in again.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isRestoring}>Cancel</AlertDialogCancel>
            <AlertDialogAction
              disabled={isRestoring}
              onClick={(e) => {
                e.preventDefault()
                onRestore()
              }}
            >
              {isRestoring ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Restoring…
                </>
              ) : (
                "Restore"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog
        open={deactivateDialogOpen}
        onOpenChange={setDeactivateDialogOpen}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Deactivate this user?</AlertDialogTitle>
            <AlertDialogDescription>
              The user will be soft-deleted and unable to sign in.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isDeactivating}>
              Cancel
            </AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={isDeactivating}
              onClick={(e) => {
                e.preventDefault()
                onDeactivate()
              }}
            >
              {isDeactivating ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Deactivating…
                </>
              ) : (
                "Deactivate"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  )
}

export function UserEditForm({ userId }: Readonly<{ userId: string }>) {
  const backToList = useBackToList()

  const [email, setEmail] = useState("")
  const [isActive, setIsActive] = useState(true)
  const [isLocked, setIsLocked] = useState(false)
  const [isAdminSuspended, setIsAdminSuspended] = useState(false)
  const [mustResetPassword, setMustResetPassword] = useState(false)
  const [mustResetPasswordToggle, setMustResetPasswordToggle] = useState(false)
  const [userName, setUserName] = useState("")
  const [phoneNumber, setPhoneNumber] = useState("")
  const [selectedRoles, setSelectedRoles] = useState<string[]>([])

  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isRestoring, setIsRestoring] = useState(false)
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false)
  const [submitDialogOpen, setSubmitDialogOpen] = useState(false)
  const [restoreDialogOpen, setRestoreDialogOpen] = useState(false)
  const [unlockDialogOpen, setUnlockDialogOpen] = useState(false)
  const [isUnlocking, setIsUnlocking] = useState(false)
  const [forgotPasswordDialogOpen, setForgotPasswordDialogOpen] =
    useState(false)
  const [isSendingForgotPassword, setIsSendingForgotPassword] = useState(false)
  const [resumeSuspensionDialogOpen, setResumeSuspensionDialogOpen] =
    useState(false)
  const [suspendDialogOpen, setSuspendDialogOpen] = useState(false)
  const [isResumingSuspension, setIsResumingSuspension] = useState(false)
  const [isSuspending, setIsSuspending] = useState(false)
  const [deactivateDialogOpen, setDeactivateDialogOpen] = useState(false)
  const [isDeactivating, setIsDeactivating] = useState(false)

  const pendingSubmitRef = useRef<UpdateUserPayload | null>(null)
  const [initialSnapshot, setInitialSnapshot] =
    useState<InitialSnapshot | null>(null)

  const applyLoaded = useCallback((data: UserDto) => {
    setEmail(data.email)
    setIsActive(data.isActive)
    setIsLocked(data.isLocked ?? false)
    setIsAdminSuspended(data.isAdminSuspended ?? false)
    setMustResetPassword(data.mustResetPassword ?? false)
    setMustResetPasswordToggle(data.mustResetPassword ?? false)
    setUserName(data.userName?.trim() ?? "")
    setPhoneNumber(data.phoneNumber?.trim() ?? "")
    setSelectedRoles(data.roles)
    setInitialSnapshot({
      userName: data.userName?.trim() ?? "",
      phoneNumber: data.phoneNumber?.trim() ?? "",
      roles: data.roles,
    })
  }, [])

  const currentUserId = useMemo(() => getUserIdFromToken(), [])
  const isEditingSelf =
    currentUserId != null && currentUserId !== "" && currentUserId === userId

  const { loadState, loadError } = useUserEditLoad(userId, applyLoaded)
  const { roleItems, rolesLoading } = useUserEditRoleItems()

  const isFormEditable =
    !isEditingSelf && isActive && !isLocked && !isAdminSuspended

  function isDirty(): boolean {
    const i = initialSnapshot
    if (!i) return false
    const rolesChanged =
      selectedRoles.length !== i.roles.length ||
      [...selectedRoles].sort().join(",") !== [...i.roles].sort().join(",")
    return (
      userName.trim() !== i.userName ||
      phoneNumber.trim() !== i.phoneNumber ||
      rolesChanged ||
      mustResetPasswordToggle !== mustResetPassword
    )
  }

  function requestCancel() {
    if (!isDirty()) {
      backToList("/users")
      return
    }
    setCancelDialogOpen(true)
  }

  function buildPayload(): UpdateUserPayload | null {
    const i = initialSnapshot
    if (!i) return null

    const u = userName.trim()
    if (!u) {
      toast.error("Enter a username.")
      return null
    }
    if (u.length > 256) {
      toast.error("Username is too long.")
      return null
    }

    const phoneTrim = phoneNumber.trim()
    const payload: UpdateUserPayload = {
      userName: u,
      phoneNumber: phoneTrim === "" ? "" : phoneTrim,
    }

    const rolesChanged =
      selectedRoles.length !== i.roles.length ||
      [...selectedRoles].sort().join(",") !== [...i.roles].sort().join(",")
    if (rolesChanged) {
      payload.roles = selectedRoles
    }

    if (mustResetPasswordToggle !== mustResetPassword) {
      payload.mustResetPassword = mustResetPasswordToggle
    }

    return payload
  }

  function onSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    if (isFormEditable) {
      const payload = buildPayload()
      if (payload) {
        pendingSubmitRef.current = payload
        setSubmitDialogOpen(true)
      }
    }
  }

  async function runUpdate(payload: UpdateUserPayload) {
    setIsSubmitting(true)
    try {
      const result = await updateUser(userId, payload)
      if (result.success) {
        toast.success("User updated.")
        backToList("/users", isDirty())
        return
      }
      toast.error(result.messages?.[0] ?? "Could not update user.")
    } catch {
      toast.error("Could not update user.")
    } finally {
      setIsSubmitting(false)
    }
  }

  function confirmUpdate() {
    const payload = pendingSubmitRef.current
    pendingSubmitRef.current = null
    if (!payload) return
    setSubmitDialogOpen(false)
    runUpdate(payload).catch(() => {})
  }

  async function runSendForgotPassword() {
    setIsSendingForgotPassword(true)
    try {
      const result = await sendPasswordReset(userId)
      if (result.success) {
        toast.success("Password reset sent.")
        setForgotPasswordDialogOpen(false)
        return
      }
      toast.error("Could not send password reset.")
    } catch {
      toast.error("Could not send password reset.")
    } finally {
      setIsSendingForgotPassword(false)
    }
  }

  async function runRestore() {
    setIsRestoring(true)
    try {
      const result = await restoreUser(userId)
      if (result.success) {
        toast.success("User restored.")
        setRestoreDialogOpen(false)
        await reloadUserOrFallback(userId, applyLoaded, () => setIsActive(true))
        return
      }
      toast.error("Could not restore user.")
    } catch {
      toast.error("Could not restore user.")
    } finally {
      setIsRestoring(false)
    }
  }

  async function runUnlock() {
    setIsUnlocking(true)
    try {
      const result = await unlockUser(userId)
      if (result.success) {
        toast.success("User unlocked.")
        setUnlockDialogOpen(false)
        await reloadUserOrFallback(userId, applyLoaded, () =>
          setIsLocked(false)
        )
        return
      }
      toast.error("Could not unlock user.")
    } catch {
      toast.error("Could not unlock user.")
    } finally {
      setIsUnlocking(false)
    }
  }

  async function runResumeSuspension() {
    setIsResumingSuspension(true)
    try {
      const result = await resumeSuspension(userId)
      if (result.success) {
        toast.success("Account resumed.")
        setResumeSuspensionDialogOpen(false)
        await reloadUserOrFallback(userId, applyLoaded, () =>
          setIsAdminSuspended(false)
        )
        return
      }
      toast.error("Could not resume account.")
    } catch {
      toast.error("Could not resume account.")
    } finally {
      setIsResumingSuspension(false)
    }
  }

  async function runSuspend() {
    setIsSuspending(true)
    try {
      const result = await suspendUser(userId)
      if (result.success) {
        toast.success("User suspended.")
        setSuspendDialogOpen(false)
        await reloadUserOrFallback(userId, applyLoaded, () =>
          setIsAdminSuspended(true)
        )
        return
      }
      toast.error("Could not suspend user.")
    } catch {
      toast.error("Could not suspend user.")
    } finally {
      setIsSuspending(false)
    }
  }

  async function runDeactivate() {
    setIsDeactivating(true)
    try {
      const result = await deleteUser(userId)
      if (result.success) {
        toast.success("User deactivated.")
        setDeactivateDialogOpen(false)
        backToList("/users", isDirty())
        return
      }
      toast.error("Could not deactivate user.")
    } catch {
      toast.error("Could not deactivate user.")
    } finally {
      setIsDeactivating(false)
    }
  }

  const fieldsDisabled =
    isEditingSelf ||
    !isActive ||
    isAdminSuspended ||
    isLocked ||
    isSubmitting ||
    isRestoring ||
    isUnlocking ||
    isSuspending ||
    isResumingSuspension
  const cancelBusy =
    isSubmitting ||
    isRestoring ||
    isUnlocking ||
    isSuspending ||
    isResumingSuspension ||
    isDeactivating

  if (loadState === "loading") {
    return (
      <div className="text-muted-foreground flex items-center gap-2 py-8 text-sm">
        <Loader2Icon className="size-4 animate-spin" aria-hidden />
        Loading…
      </div>
    )
  }

  if (loadState === "error") {
    return (
      <div className="space-y-4 py-4">
        <p className="text-destructive text-sm">{loadError}</p>
        <Button
          type="button"
          variant="outline"
          onClick={() => backToList("/users")}
        >
          Back to list
        </Button>
      </div>
    )
  }

  return (
    <>
      <form onSubmit={onSubmit} className="space-y-6">
        {isEditingSelf ? (
          <Alert className="border-muted-foreground/40 bg-muted/40 text-foreground">
            <AlertDescription>
              This is your own account — it is read-only here. Use the profile
              page to edit your details.
            </AlertDescription>
          </Alert>
        ) : null}
        <UserEditStatusBanners
          isActive={isActive}
          isAdminSuspended={isAdminSuspended}
          isLocked={isLocked}
          mustResetPassword={mustResetPassword}
          isRestoring={isRestoring}
          isResumingSuspension={isResumingSuspension}
          isUnlocking={isUnlocking}
          showAdminActions={!isEditingSelf}
          onRestoreClick={() => setRestoreDialogOpen(true)}
          onResumeSuspensionClick={() => setResumeSuspensionDialogOpen(true)}
          onUnlockClick={() => setUnlockDialogOpen(true)}
        />

        <div className="space-y-2">
          <Label htmlFor="user-edit-email">Email</Label>
          <Input
            id="user-edit-email"
            type="email"
            value={email}
            readOnly
            disabled
            className="bg-muted/50"
          />
          <p className="text-muted-foreground text-sm">
            The email cannot be changed.
          </p>
          {isFormEditable ? (
            <div className="pt-1">
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="shrink-0"
                disabled={cancelBusy || isSendingForgotPassword}
                onClick={() => setForgotPasswordDialogOpen(true)}
              >
                <KeyRoundIcon className="mr-2 size-4" aria-hidden />
                Send password reset
              </Button>
            </div>
          ) : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-edit-user-name">Username</Label>
          <Input
            id="user-edit-user-name"
            type="text"
            autoComplete="name"
            value={userName}
            onChange={(e) => setUserName(e.target.value)}
            placeholder="Username"
            maxLength={256}
            disabled={fieldsDisabled}
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-edit-phone">Phone (optional)</Label>
          <Input
            id="user-edit-phone"
            type="tel"
            autoComplete="tel"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
            placeholder="Phone number"
            disabled={fieldsDisabled}
          />
        </div>

        <div className="border-border flex items-start justify-between gap-3 rounded-md border p-3">
          <div className="space-y-1">
            <Label htmlFor="user-edit-must-reset-password">
              Require password reset
            </Label>
            <p className="text-muted-foreground text-xs">
              Force this user to set a new password on next sign-in.
            </p>
          </div>
          <Switch
            id="user-edit-must-reset-password"
            checked={mustResetPasswordToggle}
            onCheckedChange={setMustResetPasswordToggle}
            disabled={fieldsDisabled}
            data-testid="user-edit-must-reset-password-toggle"
          />
        </div>

        <div className="space-y-2">
          <Label>Roles</Label>
          {rolesLoading ? (
            <div className="text-muted-foreground flex items-center gap-2 text-sm">
              <Loader2Icon className="size-4 animate-spin" aria-hidden />
            </div>
          ) : (
            <div className="border-border space-y-1.5 rounded-md border p-3">
              {roleItems.map((r) => (
                <label
                  key={r.id}
                  className="flex cursor-pointer items-center gap-2.5"
                >
                  <input
                    type="checkbox"
                    checked={selectedRoles.includes(r.name)}
                    onChange={(e) => {
                      setSelectedRoles((prev) =>
                        e.target.checked
                          ? [...prev, r.name]
                          : prev.filter((x) => x !== r.name)
                      )
                    }}
                    disabled={fieldsDisabled}
                    className="accent-primary size-3.5 rounded"
                  />
                  <span className="text-sm">{r.name}</span>
                </label>
              ))}
              {selectedRoles
                .filter((r) => !roleItems.find((ri) => ri.name === r))
                .map((r) => (
                  <label
                    key={r}
                    className="flex cursor-not-allowed items-center gap-2.5 opacity-60"
                  >
                    <input
                      type="checkbox"
                      checked
                      disabled
                      className="accent-primary size-3.5 rounded"
                    />
                    <span className="text-sm">{r}</span>
                  </label>
                ))}
              {roleItems.length === 0 && selectedRoles.length === 0 && (
                <p className="text-muted-foreground text-sm">
                  No roles assigned.
                </p>
              )}
            </div>
          )}
          <p className="text-muted-foreground text-sm">
            Roles control what this user can access.
          </p>
        </div>

        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-col gap-2 sm:flex-row sm:flex-wrap">
            {!isEditingSelf && isActive && !isAdminSuspended ? (
              <Button
                type="button"
                variant="outline"
                className="border-destructive/50 text-destructive hover:bg-destructive/10"
                disabled={cancelBusy}
                onClick={() => setSuspendDialogOpen(true)}
              >
                <BanIcon className="mr-2 size-4" aria-hidden />
                Suspend
              </Button>
            ) : null}
            {!isEditingSelf && isActive ? (
              <Button
                type="button"
                variant="outline"
                className="border-destructive/50 text-destructive hover:bg-destructive/10"
                disabled={cancelBusy}
                onClick={() => setDeactivateDialogOpen(true)}
              >
                <UserRoundXIcon className="mr-2 size-4" aria-hidden />
                Deactivate
              </Button>
            ) : null}
          </div>
          <div className="flex items-center justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              onClick={requestCancel}
              disabled={cancelBusy}
            >
              Cancel
            </Button>
            <Button type="submit" disabled={fieldsDisabled || rolesLoading}>
              {isSubmitting ? (
                <>
                  <Loader2Icon
                    className="mr-2 size-4 animate-spin"
                    aria-hidden
                  />
                  Saving…
                </>
              ) : (
                "Save changes"
              )}
            </Button>
          </div>
        </div>
      </form>

      <UserEditFormDialogs
        onLeaveUsers={() => backToList("/users", isDirty())}
        cancelDialogOpen={cancelDialogOpen}
        setCancelDialogOpen={setCancelDialogOpen}
        cancelBusy={cancelBusy}
        submitDialogOpen={submitDialogOpen}
        setSubmitDialogOpen={setSubmitDialogOpen}
        onClearPendingSubmit={() => {
          pendingSubmitRef.current = null
        }}
        onConfirmUpdate={confirmUpdate}
        forgotPasswordDialogOpen={forgotPasswordDialogOpen}
        setForgotPasswordDialogOpen={setForgotPasswordDialogOpen}
        email={email}
        isSendingForgotPassword={isSendingForgotPassword}
        onSendForgotPassword={() => {
          runSendForgotPassword().catch(() => {})
        }}
        resumeSuspensionDialogOpen={resumeSuspensionDialogOpen}
        setResumeSuspensionDialogOpen={setResumeSuspensionDialogOpen}
        isResumingSuspension={isResumingSuspension}
        onResumeSuspension={() => {
          runResumeSuspension().catch(() => {})
        }}
        suspendDialogOpen={suspendDialogOpen}
        setSuspendDialogOpen={setSuspendDialogOpen}
        isSuspending={isSuspending}
        onSuspend={() => {
          runSuspend().catch(() => {})
        }}
        unlockDialogOpen={unlockDialogOpen}
        setUnlockDialogOpen={setUnlockDialogOpen}
        isUnlocking={isUnlocking}
        onUnlock={() => {
          runUnlock().catch(() => {})
        }}
        restoreDialogOpen={restoreDialogOpen}
        setRestoreDialogOpen={setRestoreDialogOpen}
        isRestoring={isRestoring}
        onRestore={() => {
          runRestore().catch(() => {})
        }}
        deactivateDialogOpen={deactivateDialogOpen}
        setDeactivateDialogOpen={setDeactivateDialogOpen}
        isDeactivating={isDeactivating}
        onDeactivate={() => {
          runDeactivate().catch(() => {})
        }}
      />

      <UnsavedChangesGuard when={isDirty()} />
    </>
  )
}
