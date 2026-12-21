import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Subject, of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { StoreService } from '../../../core/services/store.service';
import { SettingsComponent } from './settings.component';

describe('Admin SettingsComponent', () => {
  let fixture: ComponentFixture<SettingsComponent>;
  let component: SettingsComponent;
  let store: {
    adminSettings: ReturnType<typeof vi.fn>;
    updateAdminSettings: ReturnType<typeof vi.fn>;
    resetCartCount: ReturnType<typeof vi.fn>;
  };
  let auth: { logout: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    store = {
      adminSettings: vi.fn(() => of({
        fullName: 'Admin',
        email: 'old@example.com',
        currentImage: null
      })),
      updateAdminSettings: vi.fn(() => of({ message: 'Profile updated successfully.' })),
      resetCartCount: vi.fn()
    };
    auth = { logout: vi.fn() };
    TestBed.configureTestingModule({
      imports: [SettingsComponent],
      providers: [
        provideRouter([]),
        { provide: StoreService, useValue: store },
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(SettingsComponent);
    component = fixture.componentInstance;
  });

  it('blocks an email change without the current password', () => {
    fixture.detectChanges();
    component.profile()!.email = 'new@example.com';
    component.save();
    expect(store.updateAdminSettings).not.toHaveBeenCalled();
    expect(component.error()).toBe('Current password is required to change your email.');
  });

  it('logs out and navigates after an email change', () => {
    fixture.detectChanges();
    component.profile()!.email = 'new@example.com';
    component.currentPassword = 'Password1!';
    component.save();
    expect(auth.logout).toHaveBeenCalled();
    expect(store.resetCartCount).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { reason: 'account-updated' }
    });
  });

  it('logs out and navigates after a password change', () => {
    fixture.detectChanges();
    component.newPassword = 'NewPassword1!';
    component.save();
    expect(auth.logout).toHaveBeenCalled();
  });

  it('does not log out for a name-only change', () => {
    fixture.detectChanges();
    component.profile()!.fullName = 'Renamed Admin';
    component.save();
    expect(auth.logout).not.toHaveBeenCalled();
  });

  it('renders the loaded profile only after the HTTP response', async () => {
    const response = new Subject<{ fullName: string; email: string; currentImage: string | null }>();
    store.adminSettings.mockReturnValue(response);
    fixture = TestBed.createComponent(SettingsComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('form')).toBeNull();

    response.next({
      fullName: 'Loaded Admin',
      email: 'loaded@example.com',
      currentImage: null
    });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const form = fixture.nativeElement as HTMLElement;
    expect(form.querySelector('form')).not.toBeNull();
    expect((form.querySelector('input[name="fullName"]') as HTMLInputElement).value).toBe('Loaded Admin');
    expect((form.querySelector('input[name="email"]') as HTMLInputElement).value).toBe('loaded@example.com');

    const emailInput = form.querySelector('input[name="email"]') as HTMLInputElement;
    emailInput.value = 'changed@example.com';
    emailInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(form.textContent).toContain('Changing your email requires your current password.');

    component.save();
    expect(store.updateAdminSettings).not.toHaveBeenCalled();
  });
});
