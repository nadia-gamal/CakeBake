import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { buildCheckoutData } from '../../../testing/builders';
import { CheckoutComponent } from './checkout.component';

describe('CheckoutComponent', () => {
  let fixture: ComponentFixture<CheckoutComponent>;
  let component: CheckoutComponent;
  let store: {
    checkout: ReturnType<typeof vi.fn>;
    placeOrder: ReturnType<typeof vi.fn>;
  };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    store = {
      checkout: vi.fn(() => of(buildCheckoutData())),
      placeOrder: vi.fn(() => of({ message: 'ok' }))
    };
    router = { navigate: vi.fn(() => Promise.resolve(true)) };
    TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [
        { provide: StoreService, useValue: store },
        { provide: Router, useValue: router }
      ]
    });
    fixture = TestBed.createComponent(CheckoutComponent);
    component = fixture.componentInstance;
  });

  it('should place an order with the normalized leading-zero phone string', () => {
    fixture.detectChanges();
    component.form.phoneNumber = '010 1234-5678';
    component.form.deliveryAddress = 'Cairo';
    component.submit();
    expect(store.placeOrder).toHaveBeenCalledWith({
      deliveryAddress: 'Cairo',
      phoneNumber: '01012345678',
      notes: null
    });
  });

  it('should show a validation message and not call the API for an invalid phone', () => {
    fixture.detectChanges();
    component.form.phoneNumber = 'abc';
    component.submit();
    fixture.detectChanges();
    expect(store.placeOrder).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Please enter a valid phone number.');
  });

  it('should show a validation message for a short phone number', () => {
    fixture.detectChanges();
    component.form.phoneNumber = '123';
    component.submit();
    expect(store.placeOrder).not.toHaveBeenCalled();
  });

  it('should navigate to checkout success after an order succeeds', () => {
    fixture.detectChanges();
    component.form.phoneNumber = '01012345678';
    component.submit();
    expect(router.navigate).toHaveBeenCalledWith(['/checkout/success']);
  });

  it('should show the backend error message after an order fails', () => {
    store.placeOrder.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Delivery address is invalid.' }
    })));
    fixture.detectChanges();
    component.form.phoneNumber = '01012345678';
    component.submit();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Delivery address is invalid.');
  });

  it('should redirect to cart when the API returns an empty cart', () => {
    store.checkout.mockReturnValue(of(buildCheckoutData({
      items: [],
      grandTotal: 0
    })));
    fixture.detectChanges();
    expect(router.navigate).toHaveBeenCalledWith(['/cart']);
  });
});
