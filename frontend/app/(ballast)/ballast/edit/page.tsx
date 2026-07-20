import { Suspense } from "react"
import { PageHeader } from "@/components/layout/page-header/page-header"
import { BallastEditPageBody } from "@/components/features/ballast/ballast-edit-page-body"

export default function BallastEditPage() {
  return (
    <main className="container mx-auto max-w-5xl space-y-8 px-4 py-8">
      <PageHeader
        title="Edit Ballast project"
        backHref="/ballast"
        backLabel="Back to projects"
      />
      <Suspense>
        <BallastEditPageBody />
      </Suspense>
    </main>
  )
}
