import { AuthGuard } from "@/components/auth/auth-guard"
import { ForcePasswordResetModal } from "@/components/auth/force-password-reset-modal"
import { BallastShell } from "@/components/layout/shell/ballast-shell"

export default function BallastLayout({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  return (
    <AuthGuard>
      <BallastShell>{children}</BallastShell>
      <ForcePasswordResetModal />
    </AuthGuard>
  )
}
