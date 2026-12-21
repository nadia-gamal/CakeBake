import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, map, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AuthUser {
  id: string;
  email: string | null;
  fullName: string;
  imageUrl: string | null;
  roles: string[];
}

export interface StoredUser {
  email: string | null;
  fullName: string;
  roles: string[];
}

export interface TokenResponse {
  accessToken: string;
  expiresAt: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface LoginRequest {
  email: string;
  password: string;
  rememberMe: boolean;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface MessageResponse {
  message: string;
}

export interface VerifyOtpRequest {
  email: string;
  otp: string;
}

export interface ResetPasswordRequest {
  email: string;
  otp: string;
  newPassword: string;
  confirmPassword: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private base = environment.apiUrl + '/auth';

  login(data: LoginRequest): Observable<TokenResponse> {
    return this.http.post<TokenResponse>(this.base + '/login', data).pipe(tap(x => {
      this.logout();
      const storage = data.rememberMe ? localStorage : sessionStorage;
      storage.setItem('cakebake_token', x.accessToken);
      storage.setItem('cakebake_expires', x.expiresAt);
      storage.setItem('cakebake_user', JSON.stringify({
        email: x.email,
        fullName: x.fullName,
        roles: x.roles
      }));
    }));
  }

  register(data: RegisterRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.base + '/register', data);
  }

  verifyOtp(data: VerifyOtpRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.base + '/verify-otp', data);
  }

  resendOtp(email: string): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.base + '/resend-otp', { email });
  }

  forgotPassword(email: string): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.base + '/forgot-password', { email });
  }

  resetPassword(data: ResetPasswordRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(this.base + '/reset-password', data);
  }

  logout(): void {
    for (const storage of [localStorage, sessionStorage]) {
      storage.removeItem('cakebake_token');
      storage.removeItem('cakebake_user');
      storage.removeItem('cakebake_expires');
    }
  }

  signOut(): Observable<void> {
    return this.http.post<MessageResponse>(this.base + '/logout', {}).pipe(
      catchError(() => of(null)),
      tap(() => this.logout()),
      map(() => undefined)
    );
  }

  isAuthenticated(): boolean {
    const storage = localStorage.getItem('cakebake_token') ? localStorage : sessionStorage;
    const token = storage.getItem('cakebake_token');
    const expires = storage.getItem('cakebake_expires');
    const expiresAt = expires ? new Date(expires).getTime() : NaN;

    if (!token || !expires || Number.isNaN(expiresAt) || expiresAt <= Date.now()) {
      this.logout();
      return false;
    }
    return true;
  }

  user(): StoredUser | null {
    try {
      return JSON.parse(
        localStorage.getItem('cakebake_user')
        || sessionStorage.getItem('cakebake_user')
        || 'null'
      ) as StoredUser | null;
    } catch {
      return null;
    }
  }

  hasRole(role: string): boolean {
    return this.user()?.roles?.includes(role) ?? false;
  }
}
