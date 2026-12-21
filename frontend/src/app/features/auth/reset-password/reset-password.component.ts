import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { PasswordFieldComponent } from '../../../shared/components/password-field/password-field.component';

@Component({
    selector: 'app-reset-password', imports: [FormsModule, RouterLink, PasswordFieldComponent], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './reset-password.component.html'
})
export class ResetPasswordComponent {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  route = inject(ActivatedRoute);
  router = inject(Router);
  form = {
    email: this.route.snapshot.queryParamMap.get('email') || '',
    otp: '',
    newPassword: '',
    confirmPassword: ''
  };
  readonly error = signal('');
  readonly message = signal('');

  resend(): void {
    this.auth.resendOtp(this.form.email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => this.message.set(x.message),
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to resend code.')
    });
  }

  submit(): void {
    this.auth.resetPassword(this.form).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.message.set(x.message);
        setTimeout(() => this.router.navigate(['/login']), 1400);
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || e.error?.errors?.join(' ') || 'Password reset failed.')
    });
  }
}