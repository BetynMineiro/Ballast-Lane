"use client"

import { useState, useEffect, useCallback, useRef } from "react"

/**
 * Countdown timer hook. Returns seconds remaining and a reset function.
 * @param durationSeconds Total countdown duration in seconds (default 900 = 15 min).
 */
export function useCountdown(durationSeconds = 900) {
  const [secondsLeft, setSecondsLeft] = useState(durationSeconds)
  const intervalRef = useRef<ReturnType<typeof setInterval> | null>(null)

  const startInterval = useCallback(() => {
    if (intervalRef.current) clearInterval(intervalRef.current)
    intervalRef.current = setInterval(() => {
      setSecondsLeft((s) => {
        if (s <= 1) {
          if (intervalRef.current) clearInterval(intervalRef.current)
          return 0
        }
        return s - 1
      })
    }, 1000)
  }, [])

  useEffect(() => {
    startInterval()
    return () => {
      if (intervalRef.current) clearInterval(intervalRef.current)
    }
  }, [startInterval])

  const reset = useCallback(() => {
    setSecondsLeft(durationSeconds)
    startInterval()
  }, [durationSeconds, startInterval])

  const minutes = Math.floor(secondsLeft / 60)
  const seconds = secondsLeft % 60
  const formatted = `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`

  return { secondsLeft, formatted, reset, expired: secondsLeft === 0 }
}
