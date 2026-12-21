import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

function fakeJwt(payload: Record<string, unknown>): string {
  const encode = (value: object) => btoa(JSON.stringify(value))
    .replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `header.${encode(payload)}.signature`;
}

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [AuthService, provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    service.logout();
  });

  it('should store remember-me login data in localStorage', () => {
    service.login({
      email: 'admin@example.com',
      password: 'Password1!',
      rememberMe: true
    }).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.method).toBe('POST');
    req.flush({
      accessToken: fakeJwt({ exp: 9999999999 }),
      expiresAt: new Date(Date.now() + 60000).toISOString(),
      email: 'admin@example.com',
      fullName: 'Admin User',
      roles: ['Admin']
    });
    expect(localStorage.getItem('cakebake_token')).toBeTruthy();
    expect(sessionStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should store non-remember-me login data in sessionStorage', () => {
    service.login({
      email: 'customer@example.com',
      password: 'Password1!',
      rememberMe: false
    }).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/auth/login`);
    req.flush({
      accessToken: fakeJwt({ exp: 9999999999 }),
      expiresAt: new Date(Date.now() + 60000).toISOString(),
      email: 'customer@example.com',
      fullName: 'Customer User',
      roles: ['Customer']
    });
    expect(sessionStorage.getItem('cakebake_token')).toBeTruthy();
    expect(localStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should expose logged-in and admin state for a valid stored session', () => {
    localStorage.setItem('cakebake_token', fakeJwt({ exp: 9999999999 }));
    localStorage.setItem('cakebake_expires', new Date(Date.now() + 60000).toISOString());
    localStorage.setItem('cakebake_user', JSON.stringify({
      email: 'admin@example.com',
      fullName: 'Admin User',
      roles: ['Admin']
    }));
    expect(service.isAuthenticated()).toBe(true);
    expect(service.hasRole('Admin')).toBe(true);
  });

  it('should clear authentication data on logout', () => {
    localStorage.setItem('cakebake_token', 'local');
    localStorage.setItem('cakebake_user', '{}');
    localStorage.setItem('cakebake_expires', 'future');
    sessionStorage.setItem('cakebake_token', 'session');
    sessionStorage.setItem('cakebake_user', '{}');
    sessionStorage.setItem('cakebake_expires', 'future');
    service.logout();
    expect(localStorage.getItem('cakebake_token')).toBeNull();
    expect(sessionStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should call logout and clear storage even when signOut fails', () => {
    localStorage.setItem('cakebake_token', 'local');
    localStorage.setItem('cakebake_user', '{}');
    localStorage.setItem('cakebake_expires', 'future');
    service.signOut().subscribe();
    const req = http.expectOne(`${environment.apiUrl}/auth/logout`);
    expect(req.request.method).toBe('POST');
    req.flush({ message: 'failed' }, { status: 500, statusText: 'Server Error' });
    expect(localStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should report anonymous for missing stored user data', () => {
    expect(service.isAuthenticated()).toBe(false);
  });

  it('should report anonymous and clear data for a missing expiry value', () => {
    localStorage.setItem('cakebake_token', 'token');
    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should report anonymous and clear data for a malformed expiry value', () => {
    localStorage.setItem('cakebake_token', 'token');
    localStorage.setItem('cakebake_expires', 'not-a-date');
    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('cakebake_expires')).toBeNull();
  });

  it('should report anonymous and clear data for a past expiry value', () => {
    localStorage.setItem('cakebake_token', 'token');
    localStorage.setItem('cakebake_expires', new Date(Date.now() - 1000).toISOString());
    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('cakebake_expires')).toBeNull();
  });

  it('should report authenticated for a future expiry value', () => {
    localStorage.setItem('cakebake_token', 'token');
    localStorage.setItem('cakebake_expires', new Date(Date.now() + 60000).toISOString());
    expect(service.isAuthenticated()).toBe(true);
  });

  it('should return null for malformed stored user JSON', () => {
    localStorage.setItem('cakebake_user', '{bad');
    expect(service.user()).toBeNull();
  });

  it('should report anonymous and clear an expired session', () => {
    localStorage.setItem('cakebake_token', fakeJwt({ exp: 1 }));
    localStorage.setItem('cakebake_expires', new Date(Date.now() - 1000).toISOString());
    localStorage.setItem('cakebake_user', JSON.stringify({
      email: null,
      fullName: 'Expired',
      roles: ['Customer']
    }));
    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('cakebake_token')).toBeNull();
  });

  it('should return role helpers for customer and missing roles', () => {
    localStorage.setItem('cakebake_user', JSON.stringify({
      email: 'customer@example.com',
      fullName: 'Customer',
      roles: ['Customer']
    }));
    expect(service.hasRole('Customer')).toBe(true);
    expect(service.hasRole('Admin')).toBe(false);
  });
});
