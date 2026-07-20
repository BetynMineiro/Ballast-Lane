"use client"

import { useCallback, useEffect, useRef, useState } from "react"
import { useUrlFilters } from "@/lib/hooks/use-url-filters"
import type { CursorPage } from "@/lib/api/types"

/**
 * Shared state for a cursor-paginated + filtered list. Filters survive refresh /
 * Back via the URL query string; paging is forward-only ("load more"). Row
 * mutations use `patchItem` / `removeItem` (optimistic, in-place).
 */
export type UseCursorListArgs<
  TItem,
  TFilters extends Record<string, string>,
> = Readonly<{
  defaultFilters: TFilters
  debounceKeys?: ReadonlyArray<keyof TFilters>
  ready?: boolean
  fetchPage: (args: {
    cursor: string | null
    filters: TFilters
  }) => Promise<CursorPage<TItem>>
  getId?: (item: TItem) => string
  debounceMs?: number
}>

export type UseCursorListResult<
  TItem,
  TFilters extends Record<string, string>,
> = Readonly<{
  items: TItem[]
  loading: boolean
  hasNext: boolean
  cursor: string | null
  error: unknown
  filters: TFilters
  setFilter: <K extends keyof TFilters>(key: K, value: TFilters[K]) => void
  loadMore: () => void
  reload: () => void
  patchItem: (id: string, patch: Partial<TItem>) => void
  removeItem: (id: string) => void
}>

export function useCursorList<
  TItem,
  TFilters extends Record<string, string> = Record<string, string>,
>({
  defaultFilters,
  debounceKeys = [],
  ready = true,
  fetchPage,
  getId = (item: TItem) => (item as { id: string }).id,
  debounceMs = 400,
}: UseCursorListArgs<TItem, TFilters>): UseCursorListResult<TItem, TFilters> {
  const { filters, effectiveFilters, setFilter, signature } = useUrlFilters({
    defaultFilters,
    debounceKeys,
    debounceMs,
    ready,
  })

  const [items, setItems] = useState<TItem[]>([])
  const [cursor, setCursor] = useState<string | null>(null)
  const [hasNext, setHasNext] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<unknown>(null)

  const fetchPageRef = useRef(fetchPage)
  const effectiveFiltersRef = useRef(effectiveFilters)
  const cursorRef = useRef<string | null>(null)
  const reqIdRef = useRef(0)

  useEffect(() => {
    fetchPageRef.current = fetchPage
    effectiveFiltersRef.current = effectiveFilters
  }, [fetchPage, effectiveFilters])

  const runFetch = useCallback(
    async (opts: { cursor: string | null; mode: "replace" | "append" }) => {
      const reqId = ++reqIdRef.current
      setLoading(true)
      try {
        const page = await fetchPageRef.current({
          cursor: opts.cursor,
          filters: effectiveFiltersRef.current,
        })
        if (reqId !== reqIdRef.current) return
        cursorRef.current = page.nextCursor
        setCursor(page.nextCursor)
        setHasNext(page.hasNext)
        setItems((prev) =>
          opts.mode === "append" ? [...prev, ...page.items] : page.items
        )
        setError(null)
      } catch (err) {
        if (reqId !== reqIdRef.current) return
        setError(err)
      } finally {
        if (reqId === reqIdRef.current) setLoading(false)
      }
    },
    []
  )

  useEffect(() => {
    if (!ready) return
    void Promise.resolve().then(() =>
      runFetch({ cursor: null, mode: "replace" }).catch(() => {})
    )
  }, [signature, ready, runFetch])

  const loadMore = useCallback(() => {
    if (cursorRef.current == null) return
    void runFetch({ cursor: cursorRef.current, mode: "append" })
  }, [runFetch])

  const reload = useCallback(() => {
    void runFetch({ cursor: null, mode: "replace" })
  }, [runFetch])

  const patchItem = useCallback(
    (id: string, patch: Partial<TItem>) => {
      setItems((prev) =>
        prev.map((item) => (getId(item) === id ? { ...item, ...patch } : item))
      )
    },
    [getId]
  )

  const removeItem = useCallback(
    (id: string) => {
      setItems((prev) => prev.filter((item) => getId(item) !== id))
    },
    [getId]
  )

  return {
    items,
    loading,
    hasNext,
    cursor,
    error,
    filters,
    setFilter,
    loadMore,
    reload,
    patchItem,
    removeItem,
  }
}
