/** What every refusal from the API becomes. Components never look at raw responses. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    /** 422: every dish that cannot be ordered, one line each. */
    readonly problems: string[] = [],
    /** 400: the message for each field, by lower-case field name. */
    readonly fields: Record<string, string> = {},
  ) {
    super(message)
  }
}

interface ProblemDetails {
  detail?: string
  title?: string
  problems?: string[]
  errors?: Record<string, string[]>
}

/** The only place that calls fetch. */
export async function api<T>(path: string, method = 'GET', body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      method,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'No connection. Check your network and try again.')
  }

  if (response.ok) {
    return (response.status === 204 ? undefined : await response.json()) as T
  }
  throw await toError(response)
}

async function toError(response: Response): Promise<ApiError> {
  const isProblem = response.headers.get('Content-Type')?.includes('application/problem+json')
  if (!isProblem) {
    return new ApiError(response.status, 'The QuickBite API did not answer. Is it running on port 5080?')
  }

  const problem = (await response.json()) as ProblemDetails
  const fields: Record<string, string> = {}
  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    fields[fieldName(key)] = messages.join(' ')
  }
  const message = problem.detail ?? (problem.errors ? 'Please correct the fields marked below.' : problem.title)
  return new ApiError(response.status, message ?? 'Something went wrong.', problem.problems, fields)
}

/** "Name" and "$.price" both name a field of the form. */
const fieldName = (key: string) => key.replace(/^\$\.?/, '').toLowerCase()

/** Builds "?a=1&b=2", leaving out filters that are not set. */
export function query(params: Record<string, string | number | boolean | undefined>): string {
  const set = Object.entries(params).filter(([, value]) => value !== undefined && value !== '' && value !== false)
  return set.length === 0 ? '' : `?${new URLSearchParams(set.map(([key, value]) => [key, String(value)]))}`
}
