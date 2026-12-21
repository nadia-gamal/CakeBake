import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { ProfileComponent } from './profile.component';
import { AuthService } from '../../core/services/auth.service';
import { Router, provideRouter } from '@angular/router';

describe('ProfileComponent', () => {
  let fixture: ComponentFixture<ProfileComponent>;
  let component: ProfileComponent;
  let store: {
    profile: ReturnType<typeof vi.fn>;
    updateProfile: ReturnType<typeof vi.fn>;
    resetCartCount: ReturnType<typeof vi.fn>;
  };
  let auth: { logout: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    store = {
      profile: vi.fn(() => of({
        fullName: 'Test User',
        email: 'test@example.com',
        currentImage: null
      })),
      updateProfile: vi.fn(() => of({ message: 'Profile updated.' })),
      resetCartCount: vi.fn()
    };
    auth = { logout: vi.fn() };
    TestBed.configureTestingModule({
      imports: [ProfileComponent],
      providers: [
        provideRouter([]),
        { provide: StoreService, useValue: store },
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;
  });

  it('should send profile updates as FormData', () => {
    fixture.detectChanges();
    component.save();
    const formData = store.updateProfile.mock.calls[0]?.[0] as FormData;
    expect(formData).toBeInstanceOf(FormData);
    expect(formData.get('FullName')).toBe('Test User');
    expect(formData.get('Email')).toBe('test@example.com');
  });

  it('should show a success message after profile update', () => {
    fixture.detectChanges();
    component.save();
    fixture.detectChanges();
    expect(component.message()).toBe('Profile updated.');
  });

  it('should show the backend error message after profile update fails', () => {
    store.updateProfile.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Profile email is invalid.' }
    })));
    fixture.detectChanges();
    component.save();
    fixture.detectChanges();
    expect(component.error()).toBe('Profile email is invalid.');
  });

  it('should log out and navigate after a password change', () => {
    fixture.detectChanges();
    component.newPassword.set('NewPassword1!');
    component.save();
    expect(auth.logout).toHaveBeenCalled();
    expect(store.resetCartCount).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { reason: 'account-updated' }
    });
  });

  it('should keep the current session for a name-only change', () => {
    fixture.detectChanges();
    component.save();
    expect(auth.logout).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('renders the loaded profile only after the HTTP response', async () => {
    const response = new Subject<{ fullName: string; email: string; currentImage: string | null }>();
    store.profile.mockReturnValue(response);
    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('form')).toBeNull();

    response.next({
      fullName: 'Loaded User',
      email: 'loaded@example.com',
      currentImage: null
    });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('form')).not.toBeNull();
    expect((element.querySelector('input[name="fullName"]') as HTMLInputElement).value).toBe('Loaded User');
  });
});
