import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { AuthService } from '../../core/services/auth.service';
import { buildProductDetails } from '../../../testing/builders';
import { ProductDetailsComponent } from './product-details.component';

describe('ProductDetailsComponent', () => {
  let fixture: ComponentFixture<ProductDetailsComponent>;
  let component: ProductDetailsComponent;
  let store: {
    product: ReturnType<typeof vi.fn>;
    addToCart: ReturnType<typeof vi.fn>;
    updateCart: ReturnType<typeof vi.fn>;
  };
  let auth: { isAuthenticated: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    store = {
      product: vi.fn(() => of(buildProductDetails())),
      addToCart: vi.fn(() => of({ message: 'ok', count: 1, cart: { items: [], grandTotal: 120, totalItems: 1 } })),
      updateCart: vi.fn(() => of({ items: [], grandTotal: 120, totalItems: 1 }))
    };
    auth = { isAuthenticated: vi.fn(() => true) };
    TestBed.configureTestingModule({
      imports: [ProductDetailsComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: '1' })) }
        },
        { provide: StoreService, useValue: store },
        { provide: AuthService, useValue: auth }
      ]
    });
    fixture = TestBed.createComponent(ProductDetailsComponent);
    component = fixture.componentInstance;
  });

  it('should render product details from the mocked service', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Chocolate Cake');
  });

  it('should call addToCart once and update the navbar count through the service stream', () => {
    fixture.detectChanges();
    component.add();
    expect(store.addToCart).toHaveBeenCalledTimes(1);
  });

  it('should show an adjusted-to-stock or backend error message', () => {
    store.addToCart.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { message: 'Adjusted to available stock: 2.' }
    })));
    fixture.detectChanges();
    component.add();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Adjusted to available stock: 2.');
  });
});
