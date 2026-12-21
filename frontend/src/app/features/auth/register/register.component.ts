import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { PasswordFieldComponent } from '../../../shared/components/password-field/password-field.component';
@Component({
    selector: 'app-register', imports: [FormsModule, RouterLink, PasswordFieldComponent], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './register.component.html'
})
export class RegisterComponent {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  router = inject(Router);
  form = { fullName: '', email: '', password: '', confirmPassword: '' };
  readonly error = signal('');

  submit(): void {
    this.error.set('');
    this.auth.register(this.form).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.router.navigate(['/verify-otp'], { queryParams: { email: this.form.email } }),
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || e.error?.errors?.join(' ') || 'Registration failed.')
    });
  }
}