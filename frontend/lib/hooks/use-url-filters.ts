"use client"

import { useCallback, useEffect, useMemo, useState } from "react"
import { useRouter, usePathname } from "next/navigation"
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value"

/**
 * Keeps a set of string filters in sync with the URL query string so they
 * survive a page refresh and a browser Back. Fast-typed keys (e.g. search) can
 * be debounced before they hit the URL / trigger work.
 */
export type UseUrlFiltersResult<TFilters extends Record<string, string>> =
  Readonly<{
    filters: TFilters
    effectiveFilters: TFilters
    setFilter: <K extends keyof TFilters>(key: K, value: TFilters[K]) => void
    signature: string
  }>

function readInitialFilters<TFilters extends Record<string, string>>(
  defaultFilters: TFilters
): TFilters {
  const result = { ...defaultFilters }
  if (typeof window === "undefined") return result
  const params = new URLSearchParams(window.location.search)
  for (const key of Object.keys(defaultFilters) as Array<keyof TFilters>) {
    const raw = params.get(String(key))
    if (raw != null && raw !== "") {
      result[key] = raw as TFilters[keyof TFilters]
    }
  }
  return result
}

export function useUrlFilters<TFilters extends Record<string, string>>({
  defaultFilters,
  debounceKeys = [],
  debounceMs = 400,
  ready = true,
}: {
  defaultFilters: TFilters
  debounceKeys?: ReadonlyArray<keyof TFilters>
  debounceMs?: number
  ready?: boolean
}): UseUrlFiltersResult<TFilters> {
  const router = useRouter()
  const pathname = usePathname()

  const [filters, setFilters] = useState<TFilters>(() =>
    readInitialFilters(defaultFilters)
  )

  const debouncedFilters = useDebouncedValue(filters, debounceMs)
  const debounceKeySet = useMemo(
    () => new Set(debounceKeys.map(String)),
    [debounceKeys]
  )
  const effectiveFilters = useMemo(() => {
    const result = { ...filters }
    for (const key of debounceKeySet) {
      result[key as keyof TFilters] = debouncedFilters[key as keyof TFilters]
    }
    return result
  }, [filters, debouncedFilters, debounceKeySet])

  const signature = useMemo(
    () => JSON.stringify(effectiveFilters),
    [effectiveFilters]
  )

  useEffect(() => {
    if (!ready || typeof window === "undefined") return
    const params = new URLSearchParams(window.location.search)
    for (const key of Object.keys(defaultFilters) as Array<keyof TFilters>) {
      const value = effectiveFilters[key]
      if (value !== "" && value !== defaultFilters[key]) {
        params.set(String(key), value)
      } else {
        params.delete(String(key))
      }
    }
    const q = params.toString()
    router.replace(q ? `${pathname}?${q}` : pathname, { scroll: false })
    // Intentionally depends only on [signature, ready]: `signature` already encodes the
    // filter values, and including `router`/`pathname`/`params` would re-sync the URL on
    // every render. Narrowed deliberately.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [signature, ready])

  const setFilter = useCallback<UseUrlFiltersResult<TFilters>["setFilter"]>(
    (key, value) => {
      setFilters((prev) => ({ ...prev, [key]: value }))
    },
    []
  )

  return { filters, effectiveFilters, setFilter, signature }
}
