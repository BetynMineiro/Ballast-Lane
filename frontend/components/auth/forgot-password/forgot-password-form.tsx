"use client"

import { useState } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useRouter } from "next/navigation"
import Link from "next/link"
import { toast } from "sonner"
import { Loader2Icon } from "lucide-react"
import { forgotPassword } from "@/lib/api/auth"
import { isValidEmailForUi } from "@/lib/validation/email"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

export function ForgotPasswordForm() {
  const router = useRouter()
  const [email, setEmail] = useState("")
  const [isLoading, setIsLoading] = useState(false)
  const canSubmit = isValidEmailForUi(email)

  async function handleSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    const trimmed = email.trim()
    if (!isValidEmailForUi(email)) return
    setIsLoading(true)
    try {
      const result = await forgotPassword(trimmed)
      if (result?.success) {
        toast.success("If the email exists, a reset code was sent.")
        router.push(`/reset-password?email=${encodeURIComponent(trimmed)}`)
        return
      }
      toast.error(result?.messages?.[0] ?? "Could not send the reset code.")
      router.push("/login")
    } catch {
      toast.error("Could not send the reset code.")
      router.push("/login")
    } finally {
      setIsLoading(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <div className="space-y-2">
        <Label htmlFor="forgot-email" className="text-sm font-medium">
          Email
        </Label>
        <Input
          id="forgot-email"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          required
          disabled={isLoading}
          className="h-11 w-full"
        />
      </div>
      <Button
        type="submit"
        className="h-11 w-full font-medium"
        disabled={isLoading || !canSubmit}
      >
        {isLoading ? (
          <>
            <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
            Sending…
          </>
        ) : (
          "Send reset code"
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
