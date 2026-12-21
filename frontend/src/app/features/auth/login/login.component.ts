import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';
import { PasswordFieldComponent } from '../../../shared/components/password-field/password-field.component';
@Component({
    selector: 'app-login', imports: [FormsModule, RouterLink, PasswordFieldComponent], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './login.component.html'
})
export class LoginComponent {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  router = inject(Router);
  route = inject(ActivatedRoute);
  form = { email: '', password: '', rememberMe: false };
  readonly error = signal('');
  readonly reason = signal('');
  readonly busy = signal(false);

  constructor() {
    const reason = this.route.snapshot.queryParamMap.get('reason');
    this.reason.set(reason === 'session-expired'
      ? 'Your session has expired. Please sign in again.'
      : reason === 'account-updated'
        ? 'Your account details changed. Please sign in again.'
        : '');
  }

  submit(): void {
    this.busy.set(true);
    this.error.set('');
    this.auth.login(this.form).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.busy.set(false);
        this.router.navigate([x.roles.includes('Admin') ? '/admin' : '/']);
      },
      error: (e: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(e.error?.message || 'Unable to sign in.');
      }
    });
  }
}