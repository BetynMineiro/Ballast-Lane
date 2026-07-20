import { PageHeader } from "@/components/layout/page-header/page-header"
import { Card, CardContent } from "@/components/ui/card"
import { RolesList } from "@/components/features/dashboard/roles/roles-list"

export default function RolesPage() {
  return (
    <main className="container mx-auto max-w-7xl space-y-8 px-4 py-8">
      <PageHeader
        title="Roles"
        description="Roles available in the system (read-only)."
      />
      <Card>
        <CardContent className="py-6">
          <RolesList />
        </CardContent>
      </Card>
    </main>
  )
}
