import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../services/auth.service';
import { adminGuard } from './admin.guard';

describe('adminGuard', () => {
  let auth: { hasRole: ReturnType<typeof vi.fn> };
  let router: { createUrlTree: ReturnType<typeof vi.fn> };
  let rootTree: UrlTree;

  beforeEach(() => {
    rootTree = new UrlTree();
    auth = { hasRole: vi.fn() };
    router = { createUrlTree: vi.fn(() => rootTree) };
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router }
      ]
    });
  });

  it('should allow an admin', () => {
    auth.hasRole.mockImplementation((role: string) => role === 'Admin');
    expect(TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never))).toBe(true);
  });

  it('should block an anonymous or customer user at the root route', () => {
    auth.hasRole.mockReturnValue(false);
    const result = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));
    expect(result).toBe(rootTree);
    expect(router.createUrlTree).toHaveBeenCalledWith(['/']);
  });
});
