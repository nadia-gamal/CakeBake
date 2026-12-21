import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { ResetPasswordComponent } from './reset-password.component';

describe('ResetPasswordComponent', () => {
  let fixture: ComponentFixture<ResetPasswordComponent>;
  let component: ResetPasswordComponent;
  let auth: { resetPassword: ReturnType<typeof vi.fn>; resendOtp: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    vi.useFakeTimers();
    auth = {
      resetPassword: vi.fn(() => of({ message: 'Password reset.' })),
      resendOtp: vi.fn(() => of({ message: 'Code resent.' }))
    };
    TestBed.configureTestingModule({
      imports: [ResetPasswordComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({ email: 'test@example.com' }) } }
        },
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ResetPasswordComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => vi.useRealTimers());

  it('should show success and navigate to login after reset succeeds', () => {
    component.submit();
    expect(auth.resetPassword).toHaveBeenCalledWith(component.form);
    expect(component.message()).toBe('Password reset.');
    vi.runAllTimers();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should show the backend error message on reset failure', () => {
    auth.resetPassword.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Passwords do not match.' }
    })));
    component.submit();
    expect(component.error()).toBe('Passwords do not match.');
  });

  it('should render required reset controls', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('[required]').length).toBeGreaterThan(0);
  });
});
