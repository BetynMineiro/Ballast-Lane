import { PageHeader } from "@/components/layout/page-header/page-header"
import { BallastProjectsList } from "@/components/features/ballast/ballast-projects-list"

export default function BallastPage() {
  return (
    <main className="container mx-auto max-w-7xl space-y-8 px-4 py-8">
      <PageHeader
        title="Ballast"
        description="Ballast projects (MAF pipeline scope). List, search and manage projects for the current product."
      />
      <BallastProjectsList />
    </main>
  )
}
