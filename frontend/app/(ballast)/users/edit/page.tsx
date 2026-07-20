import { Suspense } from "react"
import { PageHeader } from "@/components/layout/page-header/page-header"
import { Card, CardContent } from "@/components/ui/card"
import { UserEditPageBody } from "@/components/features/dashboard/users/user-edit-page-body"

export default function EditUserPage() {
  return (
    <main className="container mx-auto max-w-3xl space-y-8 px-4 py-8">
      <PageHeader
        title="Edit user"
        description="Update user details, roles and account status."
        backHref="/users"
        backLabel="Back to users"
      />
      <Card>
        <CardContent className="py-6">
          <Suspense
            fallback={
              <div className="text-muted-foreground flex items-center gap-2 py-8 text-sm">
                Loading…
              </div>
            }
          >
            <UserEditPageBody />
          </Suspense>
        </CardContent>
      </Card>
    </main>
  )
}
