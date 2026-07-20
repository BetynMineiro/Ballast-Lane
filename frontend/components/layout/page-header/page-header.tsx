import Link from "next/link"
import { ArrowLeftIcon } from "lucide-react"
import { cn } from "@/lib/core/utils"

type PageHeaderProps = Readonly<{
  title: React.ReactNode
  description?: React.ReactNode
  /** Actions (buttons) aligned right on desktop. */
  actions?: React.ReactNode
  /** When set, renders a "back" link above the title pointing to this route. */
  backHref?: string
  /** Accessible/visible label for the back link. */
  backLabel?: string
  className?: string
}>

export function PageHeader({
  title,
  description,
  actions,
  backHref,
  backLabel = "Back",
  className,
}: PageHeaderProps) {
  return (
    <div
      className={cn(
        "flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between sm:gap-6",
        className
      )}
    >
      <div className="min-w-0 flex-1">
        {backHref ? (
          <Link
            href={backHref}
            className="text-muted-foreground hover:text-foreground focus-visible:ring-ring/50 mb-2 -ml-1 inline-flex items-center gap-1.5 rounded-md px-1 py-0.5 text-sm font-medium transition-colors outline-none focus-visible:ring-3"
          >
            <ArrowLeftIcon className="size-4 shrink-0" aria-hidden />
            {backLabel}
          </Link>
        ) : null}
        <h1 className="text-foreground text-2xl font-semibold tracking-tight text-balance sm:text-3xl">
          {title}
        </h1>
        {description && (
          <p className="text-muted-foreground mt-1.5 text-sm leading-relaxed text-pretty sm:mt-2">
            {description}
          </p>
        )}
      </div>
      {actions && (
        <div className="flex shrink-0 flex-wrap items-center gap-2">
          {actions}
        </div>
      )}
    </div>
  )
}
