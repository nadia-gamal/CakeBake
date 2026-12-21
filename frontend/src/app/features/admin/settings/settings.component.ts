import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../../core/services/store.service';
import { AdminSettingsProfile } from '../../../core/models/admin.model';
import { AuthService } from '../../../core/services/auth.service';
import { Router } from '@angular/router';
import { PasswordFieldComponent } from '../../../shared/components/password-field/password-field.component';

@Component({
  selector: 'app-admin-settings',
  imports: [FormsModule, PasswordFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './settings.component.html'
})
export class SettingsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  api = inject(StoreService);
  readonly profile = signal<AdminSettingsProfile | null>(null);
  readonly loadedEmail = signal('');
  readonly message = signal('');
  readonly error = signal('');
  file?: File;
  currentPassword = '';
  newPassword = '';
  confirmPassword = '';
  readonly previewUrl = signal('assets/original-assets/img/CAKEBAKE-logo.png');

  ngOnInit(): void {
    this.api.adminSettings().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => {
      this.profile.set(x);
      this.loadedEmail.set(x.email);
      this.previewUrl.set(x.currentImage || 'assets/original-assets/img/CAKEBAKE-logo.png');
    });
  }

  select(e: Event): void {
    const f = (e.target as HTMLInputElement).files?.[0];
    if (f) {
      this.file = f;
      this.previewUrl.set(URL.createObjectURL(f));
    }
  }

  save(): void {
    const profile = this.profile();
    if (!profile) return;
    const emailChanged = profile.email !== this.loadedEmail();
    if (emailChanged && !this.currentPassword.trim()) {
      this.error.set('Current password is required to change your email.');
      return;
    }
    const d = new FormData();
    d.append('FullName', profile.fullName);
    d.append('Email', profile.email);
    d.append('CurrentPassword', this.currentPassword);
    d.append('NewPassword', this.newPassword);
    d.append('ConfirmPassword', this.confirmPassword);
    if (this.file) d.append('Image', this.file);
    this.api.updateAdminSettings(d).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.message.set(x.message);
        if (emailChanged || this.newPassword.trim()) {
          this.auth.logout();
          this.api.resetCartCount?.();
          void this.router.navigate(['/login'], {
            queryParams: { reason: 'account-updated' }
          });
        }
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to save settings.')
    });
  }
}