import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../core/services/store.service';
import { Profile } from '../../core/models/profile.model';
import { AuthService } from '../../core/services/auth.service';
import { Router } from '@angular/router';
import { PasswordFieldComponent } from '../../shared/components/password-field/password-field.component';

@Component({
  selector: 'app-profile',
  imports: [FormsModule, PasswordFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profile.component.html'
})
export class ProfileComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  api = inject(StoreService);
  readonly profile = signal<Profile | null>(null);
  file?: File;
  readonly previewUrl = signal('');
  readonly editing = signal(false);
  readonly passwordEditing = signal(false);
  originalName = '';
  readonly currentPassword = signal('');
  readonly newPassword = signal('');
  readonly confirmPassword = signal('');
  readonly message = signal('');
  readonly error = signal('');

  ngOnInit(): void {
    this.api.profile().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => {
      this.profile.set(x);
      this.originalName = x.fullName;
      this.previewUrl.set(x.currentImage || 'assets/original-assets/img/CAKEBAKE-logo.png');
    });
  }

  select(e: Event): void {
    const f = (e.target as HTMLInputElement).files?.[0];
    if (f) {
      this.file = f;
      this.previewUrl.set(URL.createObjectURL(f));
      this.editing.set(true);
    }
  }

  startEdit(): void { this.editing.set(true); }

  cancel(): void {
    const profile = this.profile();
    if (!profile) return;
    this.editing.set(false);
    this.passwordEditing.set(false);
    profile.fullName = this.originalName;
    this.file = undefined;
    this.previewUrl.set(profile.currentImage || 'assets/original-assets/img/CAKEBAKE-logo.png');
    this.currentPassword.set('');
    this.newPassword.set('');
    this.confirmPassword.set('');
  }

  save(): void {
    const profile = this.profile();
    if (!profile) return;
    const d = new FormData();
    d.append('FullName', profile.fullName);
    d.append('Email', profile.email || '');
    d.append('CurrentPassword', this.currentPassword());
    d.append('NewPassword', this.newPassword());
    d.append('ConfirmPassword', this.confirmPassword());
    if (this.file) d.append('Image', this.file);
    this.api.updateProfile(d).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.message.set(x.message);
        this.originalName = profile.fullName;
        if (this.newPassword().trim() || this.currentPassword().trim()) {
          this.auth.logout();
          this.api.resetCartCount?.();
          void this.router.navigate(['/login'], {
            queryParams: { reason: 'account-updated' }
          });
        }
        this.editing.set(false);
        this.passwordEditing.set(false);
        this.currentPassword.set('');
        this.newPassword.set('');
        this.confirmPassword.set('');
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || e.error?.errors?.join(' ') || 'Unable to update profile.')
    });
  }
}