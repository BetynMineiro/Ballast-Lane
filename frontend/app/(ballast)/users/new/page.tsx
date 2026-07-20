import { PageHeader } from "@/components/layout/page-header/page-header"
import { Card, CardContent } from "@/components/ui/card"
import { UserCreateForm } from "@/components/features/dashboard/users/user-create-form"

export default function NewUserPage() {
  return (
    <main className="container mx-auto max-w-3xl space-y-8 px-4 py-8">
      <PageHeader
        title="New user"
        description="Create a user account and assign roles."
        backHref="/users"
        backLabel="Back to users"
      />
      <Card>
        <CardContent className="py-6">
          <UserCreateForm />
        </CardContent>
      </Card>
    </main>
  )
}
