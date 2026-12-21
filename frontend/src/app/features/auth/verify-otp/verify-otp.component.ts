import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
@Component({
    selector: 'app-verify-otp', imports: [FormsModule, RouterLink], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './verify-otp.component.html'
})
export class VerifyOtpComponent {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  route = inject(ActivatedRoute);
  router = inject(Router);
  email = this.route.snapshot.queryParamMap.get('email') || '';
  otp = '';
  readonly otpDigits = signal(['', '', '', '', '', '']);
  readonly message = signal('');
  readonly error = signal('');

  onOtpInput(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/[^0-9]/g, '').slice(-1);
    this.otpDigits.update(digits => digits.map((digit, i) => i === index ? value : digit));
    input.value = value;
    this.otp = this.otpDigits().join('');
    if (value && index < 5) {
      (document.getElementById('otp' + (index + 1)) as HTMLInputElement | null)?.focus();
    }
  }

  onOtpKeydown(event: KeyboardEvent, index: number): void {
    const input = event.target as HTMLInputElement;
    if (event.key === 'Backspace' && !input.value && index > 0) {
      (document.getElementById('otp' + (index - 1)) as HTMLInputElement | null)?.focus();
    }
  }

  onOtpPaste(event: ClipboardEvent): void {
    event.preventDefault();
    const value = (event.clipboardData?.getData('text') || '').replace(/\D/g, '').slice(0, 6);
    this.otpDigits.set(value.split('').concat(['', '', '', '', '', '']).slice(0, 6));
    this.otp = this.otpDigits().join('');
    const focus = Math.min(value.length, 5);
    (document.getElementById('otp' + focus) as HTMLInputElement | null)?.focus();
  }

  verify(): void {
    this.auth.verifyOtp({ email: this.email, otp: this.otp }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.message.set(x.message);
        setTimeout(() => this.router.navigate(['/login']), 1200);
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Verification failed.')
    });
  }

  resend(): void {
    this.auth.resendOtp(this.email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => this.message.set(x.message),
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to resend code.')
    });
  }
}