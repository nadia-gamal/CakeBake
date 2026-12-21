import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { VerifyOtpComponent } from './verify-otp.component';

describe('VerifyOtpComponent', () => {
  let fixture: ComponentFixture<VerifyOtpComponent>;
  let component: VerifyOtpComponent;
  let auth: { verifyOtp: ReturnType<typeof vi.fn>; resendOtp: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    vi.useFakeTimers();
    auth = {
      verifyOtp: vi.fn(() => of({ message: 'Verified.' })),
      resendOtp: vi.fn(() => of({ message: 'Code resent.' }))
    };
    TestBed.configureTestingModule({
      imports: [VerifyOtpComponent],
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
    fixture = TestBed.createComponent(VerifyOtpComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => vi.useRealTimers());

  it('should show a success message and navigate after OTP verification succeeds', () => {
    component.otp = '123456';
    component.verify();
    expect(auth.verifyOtp).toHaveBeenCalledWith({ email: 'test@example.com', otp: '123456' });
    expect(component.message()).toBe('Verified.');
    vi.runAllTimers();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should show the backend error message on OTP verification failure', () => {
    auth.verifyOtp.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Invalid OTP.' }
    })));
    component.verify();
    expect(component.error()).toBe('Invalid OTP.');
  });

  it('should render six OTP digit controls', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('input').length).toBeGreaterThanOrEqual(6);
  });
});
