import { useCallback, useRef, useState } from 'react'
import { ConfigurationFailure } from '../api/configurationRequest'
export function useConfiguration<T>(load: (signal: AbortSignal) => Promise<T>) {
  const [data, setData] = useState<T>()
  const [failure, setFailure] = useState<string>()
  const [retry, setRetry] = useState(0)
  const [busy, setBusy] = useState(false)
  const active = useRef<AbortController | null>(null)
  const mount = useCallback(() => {
    const controller = new AbortController()
    const signal = controller.signal
    active.current = controller
    void load(signal).then(
      (result) => {
        if (!signal.aborted) setData(result)
      },
      (error: unknown) => {
        if (!signal.aborted)
          setFailure(error instanceof ConfigurationFailure ? error.message : 'Unable to load configuration.')
      },
    )
    return () => controller.abort()
  }, [load])
  const locked = useRef(false)
  async function run<R>(action: (signal: AbortSignal) => Promise<R>, complete: (result: R) => void) {
    const signal = active.current?.signal
    if (!signal || signal.aborted || locked.current) return
    locked.current = true
    setBusy(true)
    setFailure(undefined)
    try {
      const result = await action(signal)
      if (!signal.aborted) complete(result)
    } catch (error) {
      if (!signal.aborted)
        setFailure(
          error instanceof ConfigurationFailure
            ? error.message
            : 'Request failed. Check saved versions before trying again.',
        )
    } finally {
      locked.current = false
      if (!signal.aborted) setBusy(false)
    }
  }
  function reload() {
    setData(undefined)
    setFailure(undefined)
    setRetry(retry + 1)
  }
  return { mount, retry, data, setData, failure, setFailure, reload, busy, run }
}
