"use client"

import { useState } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useRouter } from "next/navigation"
import Link from "next/link"
import { toast } from "sonner"
import { EyeIcon, EyeOffIcon, Loader2Icon } from "lucide-react"
import { register } from "@/lib/api/auth"
import { isValidEmailForUi } from "@/lib/validation/email"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

function collectPasswordRuleErrors(password: string): string[] {
  const errors: string[] = []
  if (password.length < 8) errors.push("len")
  if (!/\d/.test(password)) errors.push("digit")
  if (!/[a-z]/.test(password)) errors.push("lower")
  if (!/[A-Z]/.test(password)) errors.push("upper")
  if (/^[a-zA-Z0-9]*$/.test(password)) errors.push("special")
  return errors
}

export function SignupForm() {
  const router = useRouter()
  const [email, setEmail] = useState("")
  const [userName, setUserName] = useState("")
  const [password, setPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [showPassword, setShowPassword] = useState(false)
  const [isLoading, setIsLoading] = useState(false)

  function validate(): boolean {
    if (!isValidEmailForUi(email)) {
      toast.error("Enter a valid email address.")
      return false
    }
    if (!userName.trim()) {
      toast.error("Enter a username.")
      return false
    }
    if (collectPasswordRuleErrors(password).length > 0) {
      toast.error(
        "Password must be at least 8 characters and include upper, lower, a digit and a symbol."
      )
      return false
    }
    if (password !== confirmPassword) {
      toast.error("Passwords do not match.")
      return false
    }
    return true
  }

  async function handleSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    if (!validate()) return
    const trimmedEmail = email.trim()
    setIsLoading(true)
    try {
      const result = await register({
        email: trimmedEmail,
        userName: userName.trim(),
        password,
      })
      if (result?.success) {
        toast.success("Account created. Check the confirmation code.")
        router.push(`/confirm-email?email=${encodeURIComponent(trimmedEmail)}`)
        return
      }
      toast.error(result?.messages?.[0] ?? "Could not create the account.")
    } catch {
      toast.error("Could not create the account.")
    } finally {
      setIsLoading(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <div className="space-y-2">
        <Label htmlFor="signup-email" className="text-sm font-medium">
          Email
        </Label>
        <Input
          id="signup-email"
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
        <Label htmlFor="signup-username" className="text-sm font-medium">
          Username
        </Label>
        <Input
          id="signup-username"
          type="text"
          autoComplete="name"
          value={userName}
          onChange={(e) => setUserName(e.target.value)}
          maxLength={256}
          required
          disabled={isLoading}
          className="h-11 w-full"
        />
      </div>
      <div className="space-y-2">
        <Label htmlFor="signup-password" className="text-sm font-medium">
          Password
        </Label>
        <div className="relative">
          <Input
            id="signup-password"
            type={showPassword ? "text" : "password"}
            autoComplete="new-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            disabled={isLoading}
            className="h-11 w-full pr-9"
          />
          <Button
            type="button"
            variant="ghost"
            size="icon-sm"
            className="text-muted-foreground hover:text-foreground absolute top-0 right-0 h-full rounded-l-none"
            onClick={() => setShowPassword((v) => !v)}
            disabled={isLoading}
            aria-label={showPassword ? "Hide password" : "Show password"}
          >
            {showPassword ? (
              <EyeOffIcon className="size-4" />
            ) : (
              <EyeIcon className="size-4" />
            )}
          </Button>
        </div>
        <p className="text-muted-foreground text-xs">
          At least 8 characters with upper, lower, a digit and a symbol.
        </p>
      </div>
      <div className="space-y-2">
        <Label htmlFor="signup-confirm" className="text-sm font-medium">
          Confirm password
        </Label>
        <Input
          id="signup-confirm"
          type="password"
          autoComplete="new-password"
          value={confirmPassword}
          onChange={(e) => setConfirmPassword(e.target.value)}
          required
          disabled={isLoading}
          className="h-11 w-full"
        />
      </div>
      <Button
        type="submit"
        className="h-11 w-full font-medium"
        disabled={isLoading}
      >
        {isLoading ? (
          <>
            <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
            Creating account…
          </>
        ) : (
          "Create account"
        )}
      </Button>
      <p className="text-center">
        <Link
          href="/login"
          className="text-muted-foreground hover:text-foreground text-sm underline underline-offset-2"
        >
          Already have an account? Sign in
        </Link>
      </p>
    </form>
  )
}
