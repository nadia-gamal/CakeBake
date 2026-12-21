import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/services/auth.service';
import { StoreService } from '../../../core/services/store.service';
import { HeaderComponent } from './header.component';

describe('HeaderComponent', () => {
  let fixture: ComponentFixture<HeaderComponent>;
  let component: HeaderComponent;
  let count: BehaviorSubject<number>;
  let auth: {
    user: ReturnType<typeof vi.fn>;
    isAuthenticated: ReturnType<typeof vi.fn>;
    hasRole: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
    signOut: ReturnType<typeof vi.fn>;
  };
  let store: {
    cartCount$: BehaviorSubject<number>;
    refreshCartCount: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  beforeEach(() => {
    count = new BehaviorSubject(0);
    auth = {
      user: vi.fn(() => null),
      isAuthenticated: vi.fn(() => false),
      hasRole: vi.fn(() => false),
      logout: vi.fn(),
      signOut: vi.fn(() => of(undefined))
    };
    store = {
      cartCount$: count,
      refreshCartCount: vi.fn(() => of({ count: 0 }))
    };
    TestBed.configureTestingModule({
      imports: [HeaderComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
        { provide: StoreService, useValue: store }
      ]
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(HeaderComponent);
    component = fixture.componentInstance;
  });

  it('should reflect cartCount emissions in the navbar', () => {
    fixture.detectChanges();
    count.next(4);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('4');
  });

  it('should hide admin links for a customer', () => {
    auth.user.mockReturnValue({
      email: 'customer@example.com',
      fullName: 'Customer User',
      roles: ['Customer']
    });
    auth.isAuthenticated.mockReturnValue(true);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Admin Dashboard');
  });

  it('should show admin links for an admin', () => {
    auth.user.mockReturnValue({
      email: 'admin@example.com',
      fullName: 'Admin User',
      roles: ['Admin']
    });
    auth.isAuthenticated.mockReturnValue(true);
    auth.hasRole.mockReturnValue(true);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Admin Dashboard');
  });

  it('should logout through the auth service and navigate home', () => {
    fixture.detectChanges();
    component.logout();
    expect(auth.signOut).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/']);
  });

  it('should stop reacting to cart count after fixture destruction', () => {
    fixture.detectChanges();
    fixture.destroy();
    expect(() => count.next(9)).not.toThrow();
  });

  it('does not render a Shop link in the anonymous main menu', () => {
    fixture.detectChanges();
    const links = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('nav.main-menu > ul > li > a'))
      .map(link => link.textContent?.trim());
    expect(links).toEqual(['Home', 'About', 'Login', 'Register']);
  });

  it('toggles the sticky class after window scroll', () => {
    Object.defineProperty(window, 'scrollY', { value: 0, configurable: true });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.sticky-wrapper')?.classList.contains('is-sticky')).toBe(false);

    Object.defineProperty(window, 'scrollY', { value: 120, configurable: true });
    window.dispatchEvent(new Event('scroll'));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.sticky-wrapper')?.classList.contains('is-sticky')).toBe(true);

    Object.defineProperty(window, 'scrollY', { value: 0, configurable: true });
    window.dispatchEvent(new Event('scroll'));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.sticky-wrapper')?.classList.contains('is-sticky')).toBe(false);
  });

  it('clears the rendered search input after logout', () => {
    fixture.detectChanges();
    const input = (fixture.nativeElement as HTMLElement).querySelector('input[name="search"]') as HTMLInputElement;
    input.value = 'cake';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    component.logout();
    fixture.detectChanges();
    expect(input.value).toBe('');
  });
});
