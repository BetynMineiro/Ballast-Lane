"use client"

import { useState, useEffect } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useSearchParams, useRouter } from "next/navigation"
import Link from "next/link"
import { toast } from "sonner"
import { EyeIcon, EyeOffIcon, Loader2Icon } from "lucide-react"
import { resetPassword, forgotPassword } from "@/lib/api/auth"
import { useCountdown } from "@/lib/hooks/use-countdown"
import { cn } from "@/lib/core/utils"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

export function ResetPasswordForm() {
  const router = useRouter()
  const searchParams = useSearchParams()
  const emailFromUrl = searchParams.get("email") ?? ""

  const [email, setEmail] = useState("")
  const [code, setCode] = useState("")
  const [newPassword, setNewPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [showNewPassword, setShowNewPassword] = useState(false)
  const [showConfirmPassword, setShowConfirmPassword] = useState(false)
  const [isLoading, setIsLoading] = useState(false)
  const [isResending, setIsResending] = useState(false)
  const countdown = useCountdown(900)

  useEffect(() => {
    if (emailFromUrl && !email) {
      const decoded = decodeURIComponent(emailFromUrl)
      queueMicrotask(() => setEmail(decoded))
    }
  }, [emailFromUrl, email])

  async function handleResend() {
    const trimmed = email.trim()
    if (!trimmed) return
    setIsResending(true)
    try {
      const result = await forgotPassword(trimmed)
      if (result?.success) {
        countdown.reset()
        toast.success("A new code was sent.")
        return
      }
      toast.error(result?.messages?.[0] ?? "Could not resend the code.")
    } catch {
      toast.error("Could not resend the code.")
    } finally {
      setIsResending(false)
    }
  }

  async function handleSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    if (newPassword !== confirmPassword) {
      toast.error("Passwords do not match.")
      return
    }
    const trimmedEmail = email.trim()
    if (!trimmedEmail || !code.trim() || !newPassword) return
    setIsLoading(true)
    try {
      const result = await resetPassword({
        email: trimmedEmail,
        code: code.trim(),
        newPassword,
      })
      if (result?.success) {
        toast.success("Password reset. You can sign in now.")
        router.push("/login")
        return
      }
      toast.error(result?.messages?.[0] ?? "Invalid or expired code.")
    } catch {
      toast.error("Invalid or expired code.")
    } finally {
      setIsLoading(false)
    }
  }

  const valid =
    email.trim() !== "" &&
    code.trim() !== "" &&
    newPassword !== "" &&
    confirmPassword !== "" &&
    newPassword === confirmPassword

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <div className="flex items-center justify-between">
        <span
          className={cn(
            "inline-flex items-center rounded-full px-3 py-1 text-xs font-medium tabular-nums",
            countdown.expired
              ? "bg-destructive/10 text-destructive"
              : "bg-muted text-muted-foreground"
          )}
        >
          {countdown.expired
            ? "Code expired"
            : `Code expires in ${countdown.formatted}`}
        </span>
        <Button
          type="button"
          variant="ghost"
          size="sm"
          className="text-primary h-auto py-1 text-xs font-medium"
          onClick={handleResend}
          disabled={isResending || isLoading}
        >
          {isResending ? (
            <>
              <Loader2Icon className="mr-1.5 size-3 animate-spin" aria-hidden />
              Resending…
            </>
          ) : (
            "Resend code"
          )}
        </Button>
      </div>
      <div className="space-y-2">
        <Label htmlFor="reset-email" className="text-sm font-medium">
          Email
        </Label>
        <Input
          id="reset-email"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          required
          disabled={isLoading}
          className="h-11 w-full"
        />
      </div>
      <div className="space-y-2">
        <Label htmlFor="reset-code" className="text-sm font-medium">
          Reset code
        </Label>
        <Input
          id="reset-code"
          type="text"
          inputMode="text"
          maxLength={8}
          autoComplete="one-time-code"
          value={code}
          onChange={(e) =>
            setCode(
              e.target.value
                .replaceAll(/[^A-Za-z0-9]/g, "")
                .toUpperCase()
                .slice(0, 8)
            )
          }
          placeholder="Enter the code"
          required
          disabled={isLoading}
          className="h-11 w-full uppercase"
        />
      </div>
      <div className="space-y-2">
        <Label htmlFor="reset-newPassword" className="text-sm font-medium">
          New password
        </Label>
        <div className="relative">
          <Input
            id="reset-newPassword"
            type={showNewPassword ? "text" : "password"}
            autoComplete="new-password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
            disabled={isLoading}
            className="h-11 w-full pr-9"
          />
          <Button
            type="button"
            variant="ghost"
            size="icon-sm"
            className="text-muted-foreground hover:text-foreground absolute top-0 right-0 h-full rounded-l-none"
            onClick={() => setShowNewPassword((v) => !v)}
            disabled={isLoading}
            aria-label={showNewPassword ? "Hide password" : "Show password"}
          >
            {showNewPassword ? (
              <EyeOffIcon className="size-4" />
            ) : (
              <EyeIcon className="size-4" />
            )}
          </Button>
        </div>
      </div>
      <div className="space-y-2">
        <Label htmlFor="reset-confirmPassword" className="text-sm font-medium">
          Confirm password
        </Label>
        <div className="relative">
          <Input
            id="reset-confirmPassword"
            type={showConfirmPassword ? "text" : "password"}
            autoComplete="new-password"
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            required
            disabled={isLoading}
            className="h-11 w-full pr-9"
          />
          <Button
            type="button"
            variant="ghost"
            size="icon-sm"
            className="text-muted-foreground hover:text-foreground absolute top-0 right-0 h-full rounded-l-none"
            onClick={() => setShowConfirmPassword((v) => !v)}
            disabled={isLoading}
            aria-label={showConfirmPassword ? "Hide password" : "Show password"}
          >
            {showConfirmPassword ? (
              <EyeOffIcon className="size-4" />
            ) : (
              <EyeIcon className="size-4" />
            )}
          </Button>
        </div>
      </div>
      <Button
        type="submit"
        className="h-11 w-full font-medium"
        disabled={isLoading || !valid || countdown.expired}
      >
        {isLoading ? (
          <>
            <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
            Resetting…
          </>
        ) : (
          "Reset password"
        )}
      </Button>
      <p className="text-center">
        <Link
          href="/login"
          className="text-muted-foreground hover:text-foreground text-sm underline underline-offset-2"
        >
          Back to sign in
        </Link>
      </p>
    </form>
  )
}
