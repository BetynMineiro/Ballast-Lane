"use client"

import { useState, useEffect } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useSearchParams, useRouter } from "next/navigation"
import Link from "next/link"
import { toast } from "sonner"
import { Loader2Icon } from "lucide-react"
import { confirmEmail, resendConfirmation } from "@/lib/api/auth"
import { useCountdown } from "@/lib/hooks/use-countdown"
import { cn } from "@/lib/core/utils"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

export function ConfirmEmailForm() {
  const router = useRouter()
  const searchParams = useSearchParams()
  const emailFromUrl = searchParams.get("email") ?? ""

  const [email, setEmail] = useState("")
  const [code, setCode] = useState("")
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
      const result = await resendConfirmation(trimmed)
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
    const trimmedEmail = email.trim()
    if (!trimmedEmail || !code.trim()) return
    setIsLoading(true)
    try {
      const result = await confirmEmail({
        email: trimmedEmail,
        code: code.trim(),
      })
      if (result?.success) {
        toast.success("Email confirmed. You can sign in now.")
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

  const valid = email.trim() !== "" && code.trim() !== ""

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
        <Label htmlFor="confirm-email" className="text-sm font-medium">
          Email
        </Label>
        <Input
          id="confirm-email"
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
        <Label htmlFor="confirm-code" className="text-sm font-medium">
          Confirmation code
        </Label>
        <Input
          id="confirm-code"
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
      <Button
        type="submit"
        className="h-11 w-full font-medium"
        disabled={isLoading || !valid}
      >
        {isLoading ? (
          <>
            <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
            Confirming…
          </>
        ) : (
          "Confirm email"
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
