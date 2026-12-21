import { describe, expect, it } from 'vitest';
import { isValidPhone, normalizePhone } from './phone';

describe('phone utils', () => {
  it('should normalize Egyptian formatted phone numbers and keep the leading zero', () => {
    expect(normalizePhone('010 1234-5678')).toBe('01012345678');
  });

  it('should normalize international formatted phone numbers', () => {
    expect(normalizePhone('+20 (101) 234 5678')).toBe('+201012345678');
  });

  it('should return an empty string when normalizing empty or whitespace input', () => {
    expect(normalizePhone('')).toBe('');
    expect(normalizePhone('   ')).toBe('');
  });

  it('should reject invalid phone values', () => {
    expect(isValidPhone(normalizePhone('abc'))).toBe(false);
    expect(isValidPhone(normalizePhone('123'))).toBe(false);
    expect(isValidPhone(normalizePhone('1234567890123456'))).toBe(false);
    expect(isValidPhone(normalizePhone('+'))).toBe(false);
  });

  it('should accept phone values with 8 and 15 digits', () => {
    expect(isValidPhone('12345678')).toBe(true);
    expect(isValidPhone('123456789012345')).toBe(true);
  });

  it('should accept normalized Egyptian international format', () => {
    expect(isValidPhone(normalizePhone('+20 (101) 234 5678'))).toBe(true);
  });
});
