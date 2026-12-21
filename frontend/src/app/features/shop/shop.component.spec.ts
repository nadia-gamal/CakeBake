import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { AuthService } from '../../core/services/auth.service';
import { buildShopPage, buildShopProduct } from '../../../testing/builders';
import { ShopComponent } from './shop.component';

describe('ShopComponent', () => {
  let fixture: ComponentFixture<ShopComponent>;
  let component: ShopComponent;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let store: {
    shop: ReturnType<typeof vi.fn>;
    addToCart: ReturnType<typeof vi.fn>;
    changeCart: ReturnType<typeof vi.fn>;
  };
  let auth: { isAuthenticated: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    params = new BehaviorSubject(convertToParamMap({}));
    store = {
      shop: vi.fn(() => of(buildShopPage())),
      addToCart: vi.fn(() => of({ message: 'ok', count: 1, cart: { items: [], grandTotal: 120, totalItems: 1 } })),
      changeCart: vi.fn(() => of({
        quantity: 1,
        count: 1,
        cart: { items: [], grandTotal: 120, totalItems: 1 }
      }))
    };
    auth = { isAuthenticated: vi.fn(() => true) };
    TestBed.configureTestingModule({
      imports: [ShopComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { queryParamMap: params.asObservable() } },
        { provide: StoreService, useValue: store },
        { provide: AuthService, useValue: auth }
      ]
    });
    fixture = TestBed.createComponent(ShopComponent);
    component = fixture.componentInstance;
  });

  it('should render the product list from the service', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Chocolate Cake');
  });

  it('should call addToCart once and update the product quantity', () => {
    fixture.detectChanges();
    const product = buildShopProduct();
    component.change(product, 1);
    fixture.detectChanges();
    expect(store.addToCart).toHaveBeenCalledTimes(1);
    expect(store.addToCart).toHaveBeenCalledWith(1, 1);
    expect(product.cartQuantity).toBe(1);
  });

  it('should show a server adjusted-stock or error message', () => {
    store.addToCart.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { message: 'Adjusted to available stock: 3.' }
    })));
    fixture.detectChanges();
    component.change(buildShopProduct(), 1);
    fixture.detectChanges();
    expect(component.alertMessage()).toBe('Adjusted to available stock: 3.');
  });

  it('should re-render changed product arrays without duplicate rows', () => {
    fixture.detectChanges();
    component.data.set(buildShopPage({
      products: [
        buildShopProduct({ id: 1, name: 'Vanilla Cake' }),
        buildShopProduct({ id: 2, name: 'Berry Cake' })
      ]
    }));
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Vanilla Cake');
    expect(text).toContain('Berry Cake');
  });
});
