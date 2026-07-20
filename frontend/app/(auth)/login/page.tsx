import type { Metadata } from "next"
import { LoginForm } from "@/components/auth/login/login-form"
import { AuthCardPageShell } from "@/components/auth/auth-card-page-shell"

export const metadata: Metadata = {
  title: "Sign in",
}

export default function LoginPage() {
  return (
    <AuthCardPageShell
      title="Sign in"
      description="Access your Ballast workspace."
    >
      <LoginForm />
    </AuthCardPageShell>
  )
}
