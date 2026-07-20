"use client"

import { useState } from "react"
import type { FormSubmitEvent } from "@/lib/types/form-submit-event"
import { useRouter } from "next/navigation"
import Link from "next/link"
import { toast } from "sonner"
import { EyeIcon, EyeOffIcon, Loader2Icon } from "lucide-react"
import { login } from "@/lib/api/auth"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

export function LoginForm() {
  const router = useRouter()
  const [email, setEmail] = useState("")
  const [password, setPassword] = useState("")
  const [showPassword, setShowPassword] = useState(false)
  const [isLoading, setIsLoading] = useState(false)
  const [rememberMe, setRememberMe] = useState(true)

  async function handleSubmit(e: FormSubmitEvent) {
    e.preventDefault()
    if (!email.trim() || !password) return
    setIsLoading(true)
    try {
      const result = await login({
        email: email.trim(),
        password,
        rememberMe,
      })
      if (result?.success && result?.data) {
        toast.success("Signed in.")
        router.push("/ballast")
        return
      }
      toast.error(
        result?.statusCode === 401
          ? "Invalid email or password."
          : "Could not sign in. Please try again."
      )
    } catch {
      toast.error("Could not sign in. Please try again.")
    } finally {
      setIsLoading(false)
    }
  }

  return (
    <div className="space-y-6">
      <form onSubmit={handleSubmit} className="space-y-5">
        <div className="space-y-2">
          <Label htmlFor="login-email" className="text-sm font-medium">
            Email
          </Label>
          <Input
            id="login-email"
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
          <Label htmlFor="login-password" className="text-sm font-medium">
            Password
          </Label>
          <div className="relative">
            <Input
              id="login-password"
              type={showPassword ? "text" : "password"}
              autoComplete="current-password"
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
        </div>
        <div className="flex flex-col items-end gap-1 pt-1">
          <label
            htmlFor="login-remember-me"
            className="inline-flex max-w-full cursor-pointer items-center gap-2"
          >
            <input
              id="login-remember-me"
              type="checkbox"
              checked={rememberMe}
              onChange={(e) => setRememberMe(e.target.checked)}
              disabled={isLoading}
              className="border-input accent-primary size-3.5 shrink-0 rounded border"
            />
            <span className="text-muted-foreground text-right text-xs leading-snug">
              Keep me signed in
            </span>
          </label>
        </div>
        <Button
          type="submit"
          className="h-11 w-full font-medium"
          disabled={isLoading}
        >
          {isLoading ? (
            <>
              <Loader2Icon className="mr-2 size-4 animate-spin" aria-hidden />
              Signing in…
            </>
          ) : (
            "Sign in"
          )}
        </Button>
        <div className="flex justify-center pt-1">
          <Link
            href="/forgot-password"
            className="text-muted-foreground hover:text-foreground text-xs underline-offset-2 hover:underline"
          >
            Forgot your password?
          </Link>
        </div>
      </form>

      <div className="flex items-center gap-3">
        <span className="border-border flex-1 border-t" aria-hidden />
        <span className="text-muted-foreground text-xs tracking-wider uppercase">
          New here?
        </span>
        <span className="border-border flex-1 border-t" aria-hidden />
      </div>

      <div className="text-center">
        <Link
          href="/signup"
          className="text-primary text-sm font-medium underline-offset-2 hover:underline"
        >
          Create a client account
        </Link>
      </div>
    </div>
  )
}
