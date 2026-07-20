import { PageHeader } from "@/components/layout/page-header/page-header"
import { BallastCreateForm } from "@/components/features/ballast/ballast-create-form"

export default function BallastNewPage() {
  return (
    <main className="container mx-auto max-w-3xl space-y-8 px-4 py-8">
      <PageHeader
        title="New Ballast project"
        backHref="/ballast"
        backLabel="Back to projects"
      />
      <BallastCreateForm />
    </main>
  )
}
