"use client"

import Link from "next/link"
import { useRouter } from "next/navigation"
import {
  editableTableRowA11yProps,
  stopRowDoubleClickNavigation,
} from "@/components/features/shared/list-row-double-click"
import { Button } from "@/components/ui/button"
import { Badge } from "@/components/ui/badge"
import { TableCell, TableRow } from "@/components/ui/table"
import { ConfirmDeleteAction } from "@/components/features/shared/confirm-delete-action"
import { ListRowActionTooltip } from "@/components/features/shared/list-row-action-tooltip"
import {
  BanIcon,
  PencilIcon,
  RotateCcwIcon,
  ToggleLeftIcon,
  UnlockIcon,
} from "lucide-react"
import type { UserDto } from "@/lib/api/types"

type UsersListRowProps = Readonly<{
  user: UserDto
  currentUserId: string | null
  pendingUserId: string | null
  onRestore: (userId: string) => void | Promise<void>
  onUnlock: (userId: string) => void | Promise<void>
  onResumeSuspension: (userId: string) => void | Promise<void>
  onSuspend: (userId: string) => void | Promise<void>
  onDeactivate: (userId: string) => void | Promise<void>
}>

function runAction(fn: (id: string) => void | Promise<void>, id: string) {
  Promise.resolve(fn(id)).catch(() => {})
}

function UserStatusBadges({ u }: Readonly<{ u: UserDto }>) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span>{u.isActive === false ? "Inactive" : "Active"}</span>
      {u.isActive && u.isLocked ? (
        <Badge
          variant="outline"
          className="border-warning/60 bg-warning/10 text-warning"
        >
          Locked
        </Badge>
      ) : null}
      {u.isActive && u.isAdminSuspended ? (
        <Badge
          variant="outline"
          className="border-destructive/50 bg-destructive/10 text-destructive"
        >
          Suspended
        </Badge>
      ) : null}
      {u.isActive && u.mustResetPassword ? (
        <Badge
          variant="outline"
          className="border-warning/50 bg-warning/10 text-warning"
        >
          Must reset password
        </Badge>
      ) : null}
    </div>
  )
}

function UserRowActionCells({
  u,
  userEditHref,
  pendingUserId,
  canActOnOtherUser,
  onRestore,
  onUnlock,
  onResumeSuspension,
  onSuspend,
  onDeactivate,
}: Readonly<{
  u: UserDto
  userEditHref: string
  pendingUserId: string | null
  canActOnOtherUser: boolean
  onRestore: (userId: string) => void | Promise<void>
  onUnlock: (userId: string) => void | Promise<void>
  onResumeSuspension: (userId: string) => void | Promise<void>
  onSuspend: (userId: string) => void | Promise<void>
  onDeactivate: (userId: string) => void | Promise<void>
}>) {
  return (
    <div className="flex items-center justify-end gap-0.5">
      <ListRowActionTooltip label="Edit user">
        <Button variant="ghost" size="icon-xs" asChild>
          <Link href={userEditHref} aria-label="Edit user">
            <PencilIcon className="size-4" />
          </Link>
        </Button>
      </ListRowActionTooltip>
      {u.isActive === false ? (
        <ConfirmDeleteAction
          disabled={pendingUserId === u.id}
          ariaLabel="Restore user"
          confirmTitle="Restore this user?"
          confirmDescription="The user will be reactivated and able to sign in again."
          cancelLabel="Cancel"
          confirmActionLabel="Restore"
          onConfirm={() => runAction(onRestore, u.id)}
          Icon={RotateCcwIcon}
          confirmDestructive={false}
        />
      ) : null}
      {u.isActive && u.isLocked ? (
        <ConfirmDeleteAction
          disabled={pendingUserId === u.id}
          ariaLabel="Unlock user"
          confirmTitle="Unlock this user?"
          confirmDescription="This clears the failed-login lockout so the user can sign in."
          cancelLabel="Cancel"
          confirmActionLabel="Unlock"
          onConfirm={() => runAction(onUnlock, u.id)}
          Icon={UnlockIcon}
          confirmDestructive={false}
        />
      ) : null}
      {u.isActive && u.isAdminSuspended ? (
        <ConfirmDeleteAction
          disabled={pendingUserId === u.id}
          ariaLabel="Resume suspension"
          confirmTitle="Resume this account?"
          confirmDescription="This clears the admin suspension so the user can sign in."
          cancelLabel="Cancel"
          confirmActionLabel="Resume"
          onConfirm={() => runAction(onResumeSuspension, u.id)}
          Icon={RotateCcwIcon}
          confirmDestructive={false}
        />
      ) : null}
      {canActOnOtherUser && u.isActive && !u.isAdminSuspended ? (
        <ConfirmDeleteAction
          disabled={pendingUserId === u.id}
          ariaLabel="Suspend user"
          confirmTitle="Suspend this user?"
          confirmDescription="The user will be blocked from signing in until resumed."
          cancelLabel="Cancel"
          confirmActionLabel="Suspend"
          onConfirm={() => runAction(onSuspend, u.id)}
          Icon={BanIcon}
          confirmDestructive={true}
        />
      ) : null}
      {canActOnOtherUser && u.isActive !== false ? (
        <ConfirmDeleteAction
          disabled={pendingUserId === u.id}
          ariaLabel="Deactivate user"
          confirmTitle="Deactivate this user?"
          confirmDescription="The user will be soft-deleted and unable to sign in."
          cancelLabel="Cancel"
          confirmActionLabel="Deactivate"
          onConfirm={() => runAction(onDeactivate, u.id)}
          Icon={ToggleLeftIcon}
          confirmDestructive={false}
        />
      ) : null}
    </div>
  )
}

export function UsersListRow({
  user: u,
  currentUserId,
  pendingUserId,
  onRestore,
  onUnlock,
  onResumeSuspension,
  onSuspend,
  onDeactivate,
}: UsersListRowProps) {
  const router = useRouter()
  const canActOnOtherUser = currentUserId == null || u.id !== currentUserId
  const userEditHref = `/users/edit?id=${encodeURIComponent(u.id)}`

  const goEdit = () => {
    router.push(userEditHref)
  }

  return (
    <TableRow
      className="cursor-pointer"
      title="Double-click to edit"
      {...editableTableRowA11yProps(goEdit)}
    >
      <TableCell>{u.email}</TableCell>
      <TableCell>{u.userName ?? "-"}</TableCell>
      <TableCell>{u.roles.length > 0 ? u.roles.join(", ") : "-"}</TableCell>
      <TableCell>
        <UserStatusBadges u={u} />
      </TableCell>
      <TableCell
        className="text-right"
        onDoubleClick={stopRowDoubleClickNavigation}
      >
        <div>
          <UserRowActionCells
            u={u}
            userEditHref={userEditHref}
            pendingUserId={pendingUserId}
            canActOnOtherUser={canActOnOtherUser}
            onRestore={onRestore}
            onUnlock={onUnlock}
            onResumeSuspension={onResumeSuspension}
            onSuspend={onSuspend}
            onDeactivate={onDeactivate}
          />
        </div>
      </TableCell>
    </TableRow>
  )
}
