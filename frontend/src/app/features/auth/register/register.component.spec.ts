import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { RegisterComponent } from './register.component';

describe('RegisterComponent', () => {
  let fixture: ComponentFixture<RegisterComponent>;
  let component: RegisterComponent;
  let auth: { register: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    auth = { register: vi.fn(() => of({ message: 'Registered.' })) };
    TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(RegisterComponent);
    component = fixture.componentInstance;
  });

  it('should navigate to OTP verification after registration succeeds', () => {
    component.form = {
      fullName: 'Test User',
      email: 'test@example.com',
      password: 'Password1!',
      confirmPassword: 'Password1!'
    };
    component.submit();
    expect(auth.register).toHaveBeenCalledWith(component.form);
    expect(router.navigate).toHaveBeenCalledWith(['/verify-otp'], {
      queryParams: { email: 'test@example.com' }
    });
  });

  it('should show the backend validation message on registration failure', () => {
    auth.register.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Email already exists.' }
    })));
    component.submit();
    fixture.detectChanges();
    expect(component.error()).toBe('Email already exists.');
  });

  it('should render required registration controls', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('[required]').length).toBeGreaterThan(0);
  });
});
