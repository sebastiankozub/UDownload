/** The API's reason (problem `detail`) for a refused call, or the fallback. */
export function refusal(error: any, fallback: string): string {
  return error?.error?.detail ?? fallback;
}
