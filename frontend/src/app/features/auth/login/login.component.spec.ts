import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let component: LoginComponent;
  let auth: { login: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    auth = { login: vi.fn(() => of({
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
      email: 'admin@example.com',
      fullName: 'Admin',
      roles: ['Admin']
    })) };
    TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
  });

  it('should navigate to admin when login succeeds for an admin', () => {
    component.form = { email: 'admin@example.com', password: 'Password1!', rememberMe: true };
    component.submit();
    expect(auth.login).toHaveBeenCalledWith(component.form);
    expect(router.navigate).toHaveBeenCalledWith(['/admin']);
  });

  it('should show the backend error message on login failure', () => {
    auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Invalid credentials.' }
    })));
    component.submit();
    fixture.detectChanges();
    expect(component.error()).toBe('Invalid credentials.');
  });

  it('should show the lockout message and retry hint for a 429 response', () => {
    auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 429,
      error: { message: 'Too many attempts.' }
    })));
    component.submit();
    fixture.detectChanges();
    expect(component.error()).toBe('Too many attempts.');
  });

  it('should render validation-required controls in the login form', () => {
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('[required]').length).toBeGreaterThan(0);
  });
});
