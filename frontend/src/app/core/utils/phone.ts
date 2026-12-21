export function normalizePhone(input: string): string {
  let normalized = input.trim().replace(/[\s.\-()]/g, '');
  const hasLeadingPlus = normalized.startsWith('+');

  normalized = normalized.replace(/\+/g, '');

  return hasLeadingPlus ? '+' + normalized : normalized;
}

export function isValidPhone(normalized: string): boolean {
  return /^\+?[0-9]{8,15}$/.test(normalized);
}
