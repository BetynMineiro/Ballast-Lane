import { Suspense } from "react"
import { Card, CardContent, CardHeader } from "@/components/ui/card"

type Props = Readonly<{
  title: string
  description?: string
  /** Wrap children in Suspense (needed for forms that read useSearchParams). */
  suspense?: boolean
  children: React.ReactNode
}>

/** Centered card shell for the public auth pages (login, signup, reset, etc.). */
export function AuthCardPageShell({
  title,
  description,
  suspense = false,
  children,
}: Props) {
  const body = suspense ? <Suspense>{children}</Suspense> : children
  return (
    <main className="flex min-h-[100dvh] min-h-svh flex-col items-center justify-center px-4 py-12 sm:px-6">
      <Card className="ring-border/50 shadow-primary/10 w-full max-w-[400px] shadow-lg ring-1">
        <CardHeader className="space-y-1.5 pb-2 text-center">
          <h1 className="text-xl font-semibold tracking-tight text-balance sm:text-2xl">
            {title}
          </h1>
          {description ? (
            <p className="text-muted-foreground text-sm text-pretty">
              {description}
            </p>
          ) : null}
        </CardHeader>
        <CardContent className="pt-2 pb-6">{body}</CardContent>
      </Card>
    </main>
  )
}
