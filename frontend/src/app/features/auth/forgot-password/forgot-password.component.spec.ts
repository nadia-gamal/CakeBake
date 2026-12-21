import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { ForgotPasswordComponent } from './forgot-password.component';

describe('ForgotPasswordComponent', () => {
  let fixture: ComponentFixture<ForgotPasswordComponent>;
  let component: ForgotPasswordComponent;
  let auth: { forgotPassword: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    auth = { forgotPassword: vi.fn(() => of({ message: 'Sent.' })) };
    TestBed.configureTestingModule({
      imports: [ForgotPasswordComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ForgotPasswordComponent);
    component = fixture.componentInstance;
  });

  it('should navigate to reset password after the request succeeds', () => {
    component.email = 'test@example.com';
    component.submit();
    expect(auth.forgotPassword).toHaveBeenCalledWith('test@example.com');
    expect(router.navigate).toHaveBeenCalledWith(['/reset-password'], {
      queryParams: { email: 'test@example.com' }
    });
  });

  it('should show the backend error message on forgot-password failure', () => {
    auth.forgotPassword.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Email not found.' }
    })));
    component.email = 'missing@example.com';
    component.submit();
    expect(component.error()).toBe('Email not found.');
  });

  it('should render required email validation', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[required]')).not.toBeNull();
  });
});
