import { PageHeader } from "@/components/layout/page-header/page-header"
import { ProfileCard } from "@/components/features/profile/profile-card"

export default function ProfilePage() {
  return (
    <main className="container mx-auto max-w-3xl space-y-8 px-4 py-8">
      <PageHeader
        title="Profile"
        description="Manage your account details."
        backHref="/ballast"
        backLabel="Back to projects"
      />
      <ProfileCard />
    </main>
  )
}
