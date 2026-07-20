import { Geist, Geist_Mono } from "next/font/google"
import type { Metadata } from "next"
import "./globals.css"
import { cn } from "@/lib/core/utils"
import { ThemeProvider } from "@/components/shared/theme/theme-provider"
import { TooltipProvider } from "@/components/ui/tooltip"
import { Toaster } from "@/components/ui/sonner"
import { SessionSync } from "@/components/auth/session-sync/session-sync"

const fontSans = Geist({ subsets: ["latin"], variable: "--font-sans" })
const fontMono = Geist_Mono({
  subsets: ["latin"],
  variable: "--font-mono",
})

export const metadata: Metadata = {
  metadataBase: new URL(
    process.env.NEXT_PUBLIC_SITE_URL ?? "http://localhost:4000"
  ),
  title: {
    default: "Ballast",
    template: "%s · Ballast",
  },
  description:
    "Turn requirement documents into domain models, architecture, diagrams, and PoCs.",
  applicationName: "Ballast",
  openGraph: {
    type: "website",
    siteName: "Ballast",
    title: "Ballast",
    description:
      "Turn requirement documents into domain models, architecture, diagrams, and PoCs.",
  },
  twitter: {
    card: "summary_large_image",
    title: "Ballast",
    description:
      "Turn requirement documents into domain models, architecture, diagrams, and PoCs.",
  },
}

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode
}>) {
  return (
    <html
      lang="en"
      suppressHydrationWarning
      className={cn(
        "antialiased",
        fontMono.variable,
        "font-sans",
        fontSans.variable
      )}
    >
      <body className="min-h-[100dvh] min-h-svh antialiased">
        <ThemeProvider>
          <TooltipProvider>
            <SessionSync />
            <div className="relative flex min-h-[100dvh] min-h-svh flex-col overflow-x-hidden">
              <div className="flex-1">{children}</div>
            </div>
            <Toaster />
          </TooltipProvider>
        </ThemeProvider>
      </body>
    </html>
  )
}
