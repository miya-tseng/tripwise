export function loadPage(url: string): void {
  window.location.assign(url)
}

export function safeReturnUrl(value: unknown): string | null {
  return typeof value === 'string' && value.startsWith('/') && !value.startsWith('//')
    ? value
    : null
}
