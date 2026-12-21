import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/services/auth.service';
import { StoreService } from '../../core/services/store.service';
import { HomeComponent } from './home.component';

describe('HomeComponent', () => {
  let fixture: ComponentFixture<HomeComponent>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [
        provideRouter([]),
        { provide: StoreService, useValue: { home: vi.fn(() => of({ featuredProducts: [] })) } },
        { provide: AuthService, useValue: { isAuthenticated: vi.fn(() => false) } }
      ]
    });
    fixture = TestBed.createComponent(HomeComponent);
  });

  it('keeps the empty-state text without rendering Explore All Products', () => {
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Freshly baked treats are coming soon.');
    expect(element.textContent).not.toContain('Explore All Products');
  });
});
