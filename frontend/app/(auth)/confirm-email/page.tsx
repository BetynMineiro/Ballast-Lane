import type { Metadata } from "next"
import { ConfirmEmailForm } from "@/components/auth/confirm-email/confirm-email-form"
import { AuthCardPageShell } from "@/components/auth/auth-card-page-shell"

export const metadata: Metadata = {
  title: "Confirm email",
}

export default function ConfirmEmailPage() {
  return (
    <AuthCardPageShell
      title="Confirm your email"
      description="Enter the code we sent to your email."
      suspense
    >
      <ConfirmEmailForm />
    </AuthCardPageShell>
  )
}
