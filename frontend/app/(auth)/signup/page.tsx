import type { Metadata } from "next"
import { SignupForm } from "@/components/auth/signup/signup-form"
import { AuthCardPageShell } from "@/components/auth/auth-card-page-shell"

export const metadata: Metadata = {
  title: "Create account",
}

export default function SignupPage() {
  return (
    <AuthCardPageShell
      title="Create an account"
      description="Sign up to get started with Ballast."
    >
      <SignupForm />
    </AuthCardPageShell>
  )
}
