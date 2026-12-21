import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';

@Component({
    selector: 'app-forgot-password', imports: [FormsModule, RouterLink], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './forgot-password.component.html'
})
export class ForgotPasswordComponent {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  router = inject(Router);
  email = '';
  readonly error = signal('');

  submit(): void {
    this.auth.forgotPassword(this.email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.router.navigate(['/reset-password'], { queryParams: { email: this.email } }),
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to process request.')
    });
  }
}