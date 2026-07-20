import { PageHeader } from "@/components/layout/page-header/page-header"
import { Card, CardContent } from "@/components/ui/card"
import { UsersList } from "@/components/features/dashboard/users/users-list"

export default function UsersPage() {
  return (
    <main className="container mx-auto max-w-7xl space-y-8 px-4 py-8">
      <PageHeader title="Users" description="Manage user accounts and roles." />
      <Card>
        <CardContent className="py-6">
          <UsersList />
        </CardContent>
      </Card>
    </main>
  )
}
