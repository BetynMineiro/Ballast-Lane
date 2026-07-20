import type { Metadata } from "next"
import { ResetPasswordForm } from "@/components/auth/reset-password/reset-password-form"
import { AuthCardPageShell } from "@/components/auth/auth-card-page-shell"

export const metadata: Metadata = {
  title: "Reset password",
}

export default function ResetPasswordPage() {
  return (
    <AuthCardPageShell
      title="Reset your password"
      description="Enter the code and your new password."
      suspense
    >
      <ResetPasswordForm />
    </AuthCardPageShell>
  )
}
