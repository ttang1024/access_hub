import { config } from './config'

/** Calls the gateway with the operator's bearer token and surfaces ProblemDetails messages. */
export async function apiFetch<T>(path: string, token: string | undefined, init?: RequestInit): Promise<T> {
  const response = await fetch(`${config.gatewayUrl}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...init?.headers,
    },
  })
  if (!response.ok) {
    let message = `${response.status} ${response.statusText}`
    try {
      const problem = (await response.json()) as { detail?: string; title?: string }
      message = problem.detail ?? problem.title ?? message
    } catch {
      // Not a ProblemDetails body; keep the status text.
    }
    throw new Error(message)
  }
  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}
