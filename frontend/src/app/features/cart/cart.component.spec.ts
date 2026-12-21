import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { buildCart, buildCartItem } from '../../../testing/builders';
import { CartComponent } from './cart.component';

describe('CartComponent', () => {
  let fixture: ComponentFixture<CartComponent>;
  let component: CartComponent;
  let store: {
    cart: ReturnType<typeof vi.fn>;
    changeCart: ReturnType<typeof vi.fn>;
    removeCart: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    store = {
      cart: vi.fn(() => of(buildCart())),
      changeCart: vi.fn(() => of({
        quantity: 3,
        count: 3,
        cart: buildCart({ items: [buildCartItem({ quantity: 3, totalPrice: 360 })], grandTotal: 360 })
      })),
      removeCart: vi.fn(() => of(buildCart({ items: [], grandTotal: 0, totalItems: 0 })))
    };
    TestBed.configureTestingModule({
      imports: [CartComponent],
      providers: [
        provideRouter([]),
        { provide: StoreService, useValue: store }
      ]
    });
    fixture = TestBed.createComponent(CartComponent);
    component = fixture.componentInstance;
  });

  it('should render cart items and the grand total', () => {
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Chocolate Cake');
    expect(text).toContain('240.00 EGP');
  });

  it('should call changeCart and update the rendered quantity and total', () => {
    fixture.detectChanges();
    component.change(1, 1);
    fixture.detectChanges();
    expect(store.changeCart).toHaveBeenCalledWith(1, 1);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('360.00 EGP');
  });

  it('should disable the plus button at stock quantity', () => {
    store.cart.mockReturnValue(of(buildCart({
      items: [buildCartItem({ quantity: 5, stockQuantity: 5 })]
    })));
    fixture.detectChanges();
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    const plus = Array.from(buttons).find(button => button.textContent?.trim() === '+');
    expect((plus as HTMLButtonElement).disabled).toBe(true);
  });

  it('should show a stock warning when the requested quantity exceeds stock', () => {
    store.cart.mockReturnValue(of(buildCart({
      items: [buildCartItem({
        hasStockIssue: true,
        quantity: 3,
        stockQuantity: 1,
        isAvailable: true
      })]
    })));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent)
      .toContain('This item is no longer available in the requested quantity');
  });

  it('should show an unavailable warning when hasStockIssue and isAvailable is false', () => {
    store.cart.mockReturnValue(of(buildCart({
      items: [buildCartItem({ hasStockIssue: true, isAvailable: false })]
    })));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent)
      .toContain('This item is currently unavailable');
  });

  it('should not show a stock warning for a normal item', () => {
    store.cart.mockReturnValue(of(buildCart({
      items: [buildCartItem({ hasStockIssue: false })]
    })));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent)
      .not.toContain('no longer available');
    expect((fixture.nativeElement as HTMLElement).textContent)
      .not.toContain('currently unavailable');
  });

  it('should keep the checkout button enabled for a normal cart item', () => {
    fixture.detectChanges();
    const checkout = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button')
    ).find(button => button.textContent?.includes('Proceed to Checkout')) as HTMLButtonElement;
    expect(checkout.disabled).toBe(false);
  });

  it('should disable the checkout button when an item has a stock issue', () => {
    store.cart.mockReturnValue(of(buildCart({
      items: [buildCartItem({ hasStockIssue: true })]
    })));
    fixture.detectChanges();
    const checkout = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button')
    ).find(button => button.textContent?.includes('Proceed to Checkout')) as HTMLButtonElement;
    expect(checkout.disabled).toBe(true);
  });

  it('should remove an item and update the empty cart list', () => {
    fixture.detectChanges();
    component.remove(1);
    fixture.detectChanges();
    expect(store.removeCart).toHaveBeenCalledWith(1);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Your cart is empty');
  });

  it('should re-render changed cart arrays without stale rows', () => {
    fixture.detectChanges();
    component.cart.set(buildCart({
      items: [
        buildCartItem({ productId: 1, productName: 'Vanilla Cake' }),
        buildCartItem({ productId: 2, productName: 'Berry Cake' })
      ],
      grandTotal: 480
    }));
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Vanilla Cake');
    expect(text).toContain('Berry Cake');
    expect(text).not.toContain('Chocolate Cake');
  });
});
