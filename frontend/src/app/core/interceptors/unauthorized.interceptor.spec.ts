import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';
import { StoreService } from '../services/store.service';
import { unauthorizedInterceptor } from './unauthorized.interceptor';

describe('unauthorizedInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let auth: { logout: ReturnType<typeof vi.fn> };
  let store: { resetCartCount: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    auth = { logout: vi.fn() };
    store = { resetCartCount: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unauthorizedInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: StoreService, useValue: store }
      ]
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => controller.verify());

  it('should clear and navigate once on an API 401', () => {
    let rethrown: HttpErrorResponse | undefined;
    http.get(`${environment.apiUrl}/profile`).subscribe({
      error: (error: HttpErrorResponse) => rethrown = error
    });
    controller.expectOne(`${environment.apiUrl}/profile`).flush(
      { message: 'Unauthorized' },
      { status: 401, statusText: 'Unauthorized' }
    );
    expect(auth.logout).toHaveBeenCalled();
    expect(store.resetCartCount).toHaveBeenCalledWith();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { reason: 'session-expired' }
    });
    expect(rethrown?.status).toBe(401);
  });

  it('should ignore 401 from login', () => {
    http.get(`${environment.apiUrl}/auth/login`).subscribe({ error: () => undefined });
    controller.expectOne(`${environment.apiUrl}/auth/login`).flush(
      { message: 'Unauthorized' },
      { status: 401, statusText: 'Unauthorized' }
    );
    expect(auth.logout).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('should ignore 401 from a non-api URL', () => {
    http.get('https://example.com/data').subscribe({ error: () => undefined });
    controller.expectOne('https://example.com/data').flush(
      {},
      { status: 401, statusText: 'Unauthorized' }
    );
    expect(auth.logout).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
