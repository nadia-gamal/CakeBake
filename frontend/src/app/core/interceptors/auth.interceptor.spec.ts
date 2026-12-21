import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { authInterceptor } from './auth.interceptor';
import { environment } from '../../../environments/environment';

describe('authInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('should add Bearer header when a local token exists', () => {
    localStorage.setItem('cakebake_token', 'local-token');
    http.get(`${environment.apiUrl}/test`).subscribe();
    const req = controller.expectOne(`${environment.apiUrl}/test`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer local-token');
    req.flush({});
  });

  it('should add Bearer header when only a session token exists', () => {
    sessionStorage.setItem('cakebake_token', 'session-token');
    http.get(`${environment.apiUrl}/test`).subscribe();
    const req = controller.expectOne(`${environment.apiUrl}/test`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer session-token');
    req.flush({});
  });

  it('should not attach the token to a relative app-origin URL', () => {
    localStorage.setItem('cakebake_token', 'token');
    http.get('/api/test').subscribe();
    const req = controller.expectOne('/api/test');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('should add no Authorization header when no token exists', () => {
    http.get(`${environment.apiUrl}/test`).subscribe();
    const req = controller.expectOne(`${environment.apiUrl}/test`);
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('should attach the token to an API URL', () => {
    localStorage.setItem('cakebake_token', 'token');
    http.get(`${environment.apiUrl}/test`).subscribe();
    const req = controller.expectOne(`${environment.apiUrl}/test`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer token');
    req.flush({});
  });

  it('should not attach the token to another origin', () => {
    localStorage.setItem('cakebake_token', 'token');
    http.get('https://example.com/x').subscribe();
    const req = controller.expectOne('https://example.com/x');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('should not attach the token when the API URL is only in a query string', () => {
    localStorage.setItem('cakebake_token', 'token');
    const url = `https://evil.test/?u=${environment.apiUrl}`;
    http.get(url).subscribe();
    const req = controller.expectOne(url);
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });
});
