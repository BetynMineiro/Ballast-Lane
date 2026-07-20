"use client"

import { useEffect, useRef, useState } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useBackToList } from "@/lib/navigation/use-back-to-list"
import { toast } from "sonner"
import { Loader2Icon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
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
import { ActiveState as ActiveStateValue } from "@/lib/api/active-state"
import { getRolesPage, type RoleItemDto } from "@/lib/api/roles"
import { createUser, type CreateUserPayload } from "@/lib/api/users"

function collectPasswordRuleErrors(password: string): string[] {
  const errors: string[] = []
  if (password.length < 8) errors.push("len")
  if (!/\d/.test(password)) errors.push("digit")
  if (!/[a-z]/.test(password)) errors.push("lower")
  if (!/[A-Z]/.test(password)) errors.push("upper")
  if (/^[a-zA-Z0-9]*$/.test(password)) errors.push("special")
  return errors
}

export function UserCreateForm() {
  const backToList = useBackToList()

  const [email, setEmail] = useState("")
  const [userName, setUserName] = useState("")
  const [password, setPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [phoneNumber, setPhoneNumber] = useState("")
  const [selectedRoles, setSelectedRoles] = useState<string[]>([])
  const [roleItems, setRoleItems] = useState<RoleItemDto[]>([])
  const [rolesLoading, setRolesLoading] = useState(true)

  const [isSubmitting, setIsSubmitting] = useState(false)
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false)
  const [submitDialogOpen, setSubmitDialogOpen] = useState(false)

  const pendingSubmitRef = useRef<CreateUserPayload | null>(null)

  useEffect(() => {
    let cancelled = false
    void (async () => {
      setRolesLoading(true)
      try {
        const page = await getRolesPage({
          pageSize: 500,
          cursor: null,
          searchText: null,
          activeState: ActiveStateValue.Active,
        })
        if (!cancelled) {
          setRoleItems(page.items.filter((r) => r.isActive))
        }
      } catch {
        if (!cancelled) {
          toast.error("Could not load roles.")
        }
      } finally {
        if (!cancelled) setRolesLoading(false)
      }
    })()
    return () => {
      cancelled = true
    }
  }, [])

  function isDirty(): boolean {
    return (
      email.trim() !== "" ||
      userName.trim() !== "" ||
      password !== "" ||
      confirmPassword !== "" ||
      phoneNumber.trim() !== "" ||
      selectedRoles.length > 0
    )
  }

  function requestCancel() {
    if (!isDirty()) {
      backToList("/users")
      return
    }
    setCancelDialogOpen(true)
  }

  function validateForSubmit(): CreateUserPayload | null {
    const normalizedEmail = email.trim()
    if (!normalizedEmail || !normalizedEmail.includes("@")) {
      toast.error("Enter a valid email address.")
      return null
    }
    const normalizedUserName = userName.trim()
    if (!normalizedUserName) {
      toast.error("Enter a username.")
      return null
    }
    if (normalizedUserName.length > 256) {
      toast.error("Username is too long.")
      return null
    }
    if (collectPasswordRuleErrors(password).length > 0) {
      toast.error(
        "Password must be at least 8 characters with upper, lower, a digit and a symbol."
      )
      return null
    }
    if (password !== confirmPassword) {
      toast.error("Passwords do not match.")
      return null
    }

    return {
      email: normalizedEmail,
      userName: normalizedUserName,
      password,
      phoneNumber: phoneNumber.trim() === "" ? null : phoneNumber.trim(),
      roles: selectedRoles.length > 0 ? selectedRoles : undefined,
    }
  }

  function onSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    const payload = validateForSubmit()
    if (payload) {
      pendingSubmitRef.current = payload
      setSubmitDialogOpen(true)
    }
  }

  async function runCreate(payload: CreateUserPayload) {
    setIsSubmitting(true)
    try {
      const result = await createUser(payload)
      if (result.success) {
        toast.success("User created.")
        backToList("/users", isDirty())
        return
      }
      toast.error(result.messages?.[0] ?? "Could not create user.")
    } catch {
      toast.error("Could not create user.")
    } finally {
      setIsSubmitting(false)
    }
  }

  function confirmCreate() {
    const payload = pendingSubmitRef.current
    pendingSubmitRef.current = null
    if (!payload) return
    setSubmitDialogOpen(false)
    void runCreate(payload)
  }

  return (
    <>
      <form onSubmit={onSubmit} className="space-y-6">
        <div className="space-y-2">
          <Label htmlFor="user-create-email">Email</Label>
          <Input
            id="user-create-email"
            type="email"
            autoComplete="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="name@example.com"
            disabled={isSubmitting}
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-create-user-name">Username</Label>
          <Input
            id="user-create-user-name"
            type="text"
            autoComplete="name"
            value={userName}
            onChange={(e) => setUserName(e.target.value)}
            placeholder="Username"
            maxLength={256}
            disabled={isSubmitting}
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-create-password">Password</Label>
          <Input
            id="user-create-password"
            type="password"
            autoComplete="new-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder="Password"
            disabled={isSubmitting}
          />
          <p className="text-muted-foreground text-sm">
            At least 8 characters with upper, lower, a digit and a symbol.
          </p>
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-create-password-confirm">Confirm password</Label>
          <Input
            id="user-create-password-confirm"
            type="password"
            autoComplete="new-password"
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            placeholder="Confirm password"
            disabled={isSubmitting}
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="user-create-phone">Phone (optional)</Label>
          <Input
            id="user-create-phone"
            type="tel"
            autoComplete="tel"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
            placeholder="Phone number"
            disabled={isSubmitting}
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
              {roleItems.length === 0 ? (
                <p className="text-muted-foreground text-sm">
                  No roles available. The default role will be assigned.
                </p>
              ) : (
                roleItems.map((r) => (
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
                      disabled={isSubmitting}
                      className="accent-primary size-3.5 rounded"
                    />
                    <span className="text-sm">{r.name}</span>
                  </label>
                ))
              )}
            </div>
          )}
          <p className="text-muted-foreground text-sm">
            Leave empty to assign the default role.
          </p>
        </div>

        <div className="flex items-center justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            onClick={requestCancel}
            disabled={isSubmitting}
          >
            Cancel
          </Button>
          <Button type="submit" disabled={isSubmitting || rolesLoading}>
            {isSubmitting ? (
              <>
                <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
                Creating…
              </>
            ) : (
              "Create user"
            )}
          </Button>
        </div>
      </form>

      <AlertDialog open={cancelDialogOpen} onOpenChange={setCancelDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Discard changes?</AlertDialogTitle>
            <AlertDialogDescription>
              Any information you entered will be lost.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={isSubmitting}>
              Keep editing
            </AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              disabled={isSubmitting}
              onClick={() => backToList("/users", isDirty())}
            >
              Leave
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <AlertDialog open={submitDialogOpen} onOpenChange={setSubmitDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Create this user?</AlertDialogTitle>
            <AlertDialogDescription>
              You can edit the user later.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel
              disabled={isSubmitting}
              onClick={() => {
                pendingSubmitRef.current = null
              }}
            >
              Back
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={isSubmitting}
              onClick={() => confirmCreate()}
            >
              Yes, create
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>

      <UnsavedChangesGuard when={isDirty()} />
    </>
  )
}
