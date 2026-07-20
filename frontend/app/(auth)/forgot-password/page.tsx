import type { Metadata } from "next"
import { ForgotPasswordForm } from "@/components/auth/forgot-password/forgot-password-form"
import { AuthCardPageShell } from "@/components/auth/auth-card-page-shell"

export const metadata: Metadata = {
  title: "Forgot password",
}

export default function ForgotPasswordPage() {
  return (
    <AuthCardPageShell
      title="Forgot your password?"
      description="We'll send a reset code to your email."
    >
      <ForgotPasswordForm />
    </AuthCardPageShell>
  )
}
