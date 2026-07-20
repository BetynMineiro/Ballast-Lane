"use client"

import { useCallback, useEffect, useState } from "react"
import { toast } from "sonner"
import { EyeIcon, EyeOffIcon, Loader2Icon } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardContent } from "@/components/ui/card"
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
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import { UnsavedChangesGuard } from "@/components/shared/unsaved-changes-guard"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { UserAvatar } from "@/components/shared/user/user-avatar"
import { logout } from "@/lib/api/auth"
import {
  getEmailAndNameFromToken,
  getUserIdFromToken,
} from "@/lib/auth/token-storage"
import { changePassword, getCurrentUser, updateMe } from "@/lib/api/profile"

function PasswordField({
  id,
  label,
  show,
  setShow,
  value,
  setValue,
  disabled,
  autoComplete,
}: Readonly<{
  id: string
  label: string
  show: boolean
  setShow: (fn: (v: boolean) => boolean) => void
  value: string
  setValue: (v: string) => void
  disabled: boolean
  autoComplete: string
}>) {
  return (
    <div className="space-y-2">
      <Label htmlFor={id} className="text-muted-foreground">
        {label}
      </Label>
      <div className="relative">
        <Input
          id={id}
          type={show ? "text" : "password"}
          value={value}
          onChange={(e) => setValue(e.target.value)}
          disabled={disabled}
          className="pr-9"
          autoComplete={autoComplete}
        />
        <Button
          type="button"
          variant="ghost"
          size="icon-sm"
          className="text-muted-foreground hover:text-foreground absolute top-0 right-0 h-full rounded-l-none"
          onClick={() => setShow((v) => !v)}
          disabled={disabled}
          aria-label={show ? "Hide password" : "Show password"}
        >
          {show ? (
            <EyeOffIcon className="size-4" />
          ) : (
            <EyeIcon className="size-4" />
          )}
        </Button>
      </div>
    </div>
  )
}

function useProfileData(
  userId: string | null,
  tokenEmail: string | null,
  tokenName: string | null
) {
  const [email, setEmail] = useState(tokenEmail ?? "")
  const [userName, setUserName] = useState(tokenName ?? "")
  const [phoneNumber, setPhoneNumber] = useState("")
  const [role, setRole] = useState<string | null>(null)
  // Last saved values, for the unsaved-changes guard.
  const [saved, setSaved] = useState({
    userName: (tokenName ?? "").trim(),
    phoneNumber: "",
  })

  useEffect(() => {
    if (!userId) return
    let cancelled = false
    void (async () => {
      try {
        const result = await getCurrentUser()
        if (!result.success || !result.data || cancelled) return
        const dto = result.data
        const loadedUserName = dto.userName ?? tokenName ?? ""
        const loadedPhone = dto.phoneNumber ?? ""
        setEmail(dto.email ?? tokenEmail ?? "")
        setUserName(loadedUserName)
        setPhoneNumber(loadedPhone)
        setRole(dto.roles[0] ?? null)
        setSaved({
          userName: loadedUserName.trim(),
          phoneNumber: loadedPhone.trim(),
        })
      } catch {
        // keep initial state from the token
      }
    })()
    return () => {
      cancelled = true
    }
  }, [userId, tokenEmail, tokenName])

  return {
    email,
    userName,
    setUserName,
    phoneNumber,
    setPhoneNumber,
    role,
    setRole,
    saved,
    setSaved,
  }
}

function useChangePasswordModal(userId: string | null) {
  const [open, setOpen] = useState(false)
  const [currentPassword, setCurrentPassword] = useState("")
  const [newPassword, setNewPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [changingPassword, setChangingPassword] = useState(false)
  const [showCurrentPassword, setShowCurrentPassword] = useState(false)
  const [showNewPassword, setShowNewPassword] = useState(false)
  const [showConfirmPassword, setShowConfirmPassword] = useState(false)

  const valid =
    currentPassword.trim() !== "" &&
    newPassword.trim() !== "" &&
    confirmPassword.trim() !== "" &&
    newPassword === confirmPassword

  const resetAndClose = useCallback(() => {
    setOpen(false)
    setCurrentPassword("")
    setNewPassword("")
    setConfirmPassword("")
    setShowCurrentPassword(false)
    setShowNewPassword(false)
    setShowConfirmPassword(false)
  }, [])

  const closeModal = useCallback(() => {
    if (!changingPassword) resetAndClose()
  }, [changingPassword, resetAndClose])

  const handleSubmit = useCallback(async () => {
    if (!userId) return
    if (newPassword !== confirmPassword) {
      toast.error("Passwords do not match.")
      return
    }
    if (!currentPassword.trim() || !newPassword.trim()) {
      toast.error("Please fill in all fields.")
      return
    }
    setChangingPassword(true)
    try {
      const result = await changePassword(userId, {
        currentPassword: currentPassword.trim(),
        newPassword: newPassword.trim(),
      })
      if (result.success) {
        toast.success("Password changed. Please sign in again.")
        resetAndClose()
        await logout()
        globalThis.window.location.href = "/login"
        return
      }
      toast.error(result.messages?.[0] ?? "Could not change password.")
    } catch {
      toast.error("Could not change password.")
    } finally {
      setChangingPassword(false)
    }
  }, [userId, newPassword, confirmPassword, currentPassword, resetAndClose])

  return {
    open,
    setOpen,
    currentPassword,
    setCurrentPassword,
    newPassword,
    setNewPassword,
    confirmPassword,
    setConfirmPassword,
    changingPassword,
    showCurrentPassword,
    setShowCurrentPassword,
    showNewPassword,
    setShowNewPassword,
    showConfirmPassword,
    setShowConfirmPassword,
    changePasswordValid: valid,
    handleChangePassword: handleSubmit,
    closeModal,
  }
}

export function ProfileCard() {
  const userId = getUserIdFromToken()
  const { email: tokenEmail, name: tokenName } = getEmailAndNameFromToken()

  const {
    email,
    userName,
    setUserName,
    phoneNumber,
    setPhoneNumber,
    role,
    setRole,
    saved,
    setSaved,
  } = useProfileData(userId, tokenEmail, tokenName)

  const modal = useChangePasswordModal(userId)
  const [saving, setSaving] = useState(false)
  const [saveDialogOpen, setSaveDialogOpen] = useState(false)

  const isDirty =
    userName.trim() !== saved.userName ||
    phoneNumber.trim() !== saved.phoneNumber

  const handleSave = useCallback(async () => {
    if (!userId) return
    setSaving(true)
    try {
      const result = await updateMe({
        userName: userName.trim() || null,
        phoneNumber: phoneNumber.trim() || null,
      })
      if (result.success && result.data) {
        const savedUserName = result.data.userName ?? ""
        const savedPhone = result.data.phoneNumber ?? ""
        setUserName(savedUserName)
        setPhoneNumber(savedPhone)
        setRole(result.data.roles[0] ?? null)
        setSaved({
          userName: savedUserName.trim(),
          phoneNumber: savedPhone.trim(),
        })
        toast.success("Profile saved.")
      } else {
        toast.error(result.messages?.[0] ?? "Could not save profile.")
      }
    } catch {
      toast.error("Could not save profile.")
    } finally {
      setSaving(false)
    }
  }, [
    userId,
    userName,
    phoneNumber,
    setUserName,
    setPhoneNumber,
    setRole,
    setSaved,
  ])

  const requestSave = useCallback(() => {
    if (!isDirty) {
      toast.info("No changes to save.")
      return
    }
    setSaveDialogOpen(true)
  }, [isDirty])

  const confirmSave = useCallback(() => {
    setSaveDialogOpen(false)
    void handleSave()
  }, [handleSave])

  if (!userId) return null

  return (
    <>
      <Card id="profile" className="overflow-hidden">
        <CardContent className="p-0">
          <div className="border-border/60 bg-muted/20 relative flex flex-col gap-5 border-b px-4 py-6 sm:flex-row sm:items-center sm:gap-8 sm:px-6">
            {role != null && (
              <Badge
                variant="secondary"
                className="bg-success/15 text-success ring-success/40 absolute top-4 right-4 shrink-0 ring-1 sm:top-6 sm:right-6"
              >
                {role}
              </Badge>
            )}
            <UserAvatar
              email={email}
              name={userName || tokenName}
              size="lg"
              className="ring-border size-24 ring-2 sm:size-28"
            />
            <div className="min-w-0">
              <p className="text-lg font-medium">{userName || email}</p>
              <p className="text-muted-foreground text-sm">{email}</p>
            </div>
          </div>

          <div className="flex flex-col gap-6 px-4 py-6 sm:px-6">
            <h3 className="text-muted-foreground text-sm font-medium">
              Profile data
            </h3>
            <div className="space-y-2">
              <Label
                htmlFor="profile-userName"
                className="text-muted-foreground"
              >
                Username
              </Label>
              <Input
                id="profile-userName"
                value={userName}
                onChange={(e) => setUserName(e.target.value)}
                placeholder="Username"
                className="text-base"
              />
            </div>
            <div className="grid gap-6 sm:grid-cols-1 md:grid-cols-2">
              <div className="space-y-2">
                <Label className="text-muted-foreground">Email</Label>
                <p className="border-input bg-muted/40 text-muted-foreground rounded-md border px-3 py-2.5 text-sm">
                  {email || "—"}
                </p>
              </div>
              <div className="space-y-2">
                <Label
                  htmlFor="profile-phone"
                  className="text-muted-foreground"
                >
                  Phone
                </Label>
                <Input
                  id="profile-phone"
                  type="tel"
                  value={phoneNumber}
                  onChange={(e) => setPhoneNumber(e.target.value)}
                  placeholder="Phone number"
                />
              </div>
            </div>
            <div className="flex flex-wrap gap-3 pt-2">
              <Button
                type="button"
                onClick={requestSave}
                disabled={saving}
                className="min-w-[10rem]"
              >
                {saving ? (
                  <Loader2Icon className="size-4 animate-spin" />
                ) : null}
                <span className={saving ? "ml-2" : ""}>
                  {saving ? "Saving…" : "Save"}
                </span>
              </Button>
              <Button
                type="button"
                variant="secondary"
                onClick={() => modal.setOpen(true)}
                className="min-w-[10rem]"
              >
                Change password
              </Button>
            </div>
          </div>
        </CardContent>
      </Card>

      <Dialog
        open={modal.open}
        onOpenChange={(isOpen) => {
          if (!isOpen) modal.closeModal()
        }}
      >
        <DialogContent
          showCloseButton={false}
          onInteractOutside={(e) => e.preventDefault()}
          onEscapeKeyDown={(e) => e.preventDefault()}
          className="sm:max-w-md"
        >
          <DialogHeader>
            <DialogTitle>Change password</DialogTitle>
          </DialogHeader>
          <div className="space-y-4 py-2">
            <PasswordField
              id="modal-currentPassword"
              label="Current password"
              show={modal.showCurrentPassword}
              setShow={modal.setShowCurrentPassword}
              value={modal.currentPassword}
              setValue={modal.setCurrentPassword}
              disabled={modal.changingPassword}
              autoComplete="current-password"
            />
            <PasswordField
              id="modal-newPassword"
              label="New password"
              show={modal.showNewPassword}
              setShow={modal.setShowNewPassword}
              value={modal.newPassword}
              setValue={modal.setNewPassword}
              disabled={modal.changingPassword}
              autoComplete="new-password"
            />
            <PasswordField
              id="modal-confirmPassword"
              label="Confirm password"
              show={modal.showConfirmPassword}
              setShow={modal.setShowConfirmPassword}
              value={modal.confirmPassword}
              setValue={modal.setConfirmPassword}
              disabled={modal.changingPassword}
              autoComplete="new-password"
            />
          </div>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={modal.closeModal}
              disabled={modal.changingPassword}
            >
              Cancel
            </Button>
            <Button
              type="button"
              onClick={modal.handleChangePassword}
              disabled={modal.changingPassword || !modal.changePasswordValid}
            >
              {modal.changingPassword ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              <span className={modal.changingPassword ? "ml-2" : ""}>
                {modal.changingPassword ? "Saving…" : "Confirm"}
              </span>
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <AlertDialog open={saveDialogOpen} onOpenChange={setSaveDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Save changes?</AlertDialogTitle>
            <AlertDialogDescription>
              Your profile details will be updated with these values.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={saving}>Cancel</AlertDialogCancel>
            <AlertDialogAction onClick={confirmSave} disabled={saving}>
              Yes, save
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <UnsavedChangesGuard when={isDirty} />
    </>
  )
}
