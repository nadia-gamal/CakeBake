import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../../environments/environment';
import { StoreService } from './store.service';

describe('StoreService', () => {
  let service: StoreService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [StoreService, provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(StoreService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should place an order with a string phone and reset the cart count on success', () => {
    const request = { deliveryAddress: 'Cairo', phoneNumber: '01012345678', notes: null };
    let count = -1;
    service.cartCount$.subscribe(x => count = x);
    service.placeOrder(request).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/orders`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({ message: 'ok' });
    expect(count).toBe(0);
  });

  it('should update the cart count from the add-to-cart response', () => {
    let count = -1;
    service.cartCount$.subscribe(x => count = x);
    service.addToCart(1, 2).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/cart/items`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ productId: 1, quantity: 2 });
    req.flush({ message: 'ok', count: 3, cart: { items: [], grandTotal: 0, totalItems: 3 } });
    expect(count).toBe(3);
  });

  it('should send update-cart and refresh the count with a GET request', () => {
    service.updateCart(1, 4).subscribe();
    const put = http.expectOne(`${environment.apiUrl}/cart/items`);
    expect(put.request.method).toBe('PUT');
    expect(put.request.body).toEqual({ productId: 1, quantity: 4 });
    put.flush({ items: [], grandTotal: 0, totalItems: 4 });
    const get = http.expectOne(`${environment.apiUrl}/cart/count`);
    expect(get.request.method).toBe('GET');
    get.flush({ count: 4 });
  });

  it('should send remove-cart and refresh the count with a GET request', () => {
    service.removeCart(1).subscribe();
    const del = http.expectOne(`${environment.apiUrl}/cart/items/1`);
    expect(del.request.method).toBe('DELETE');
    del.flush({ items: [], grandTotal: 0, totalItems: 0 });
    const get = http.expectOne(`${environment.apiUrl}/cart/count`);
    expect(get.request.method).toBe('GET');
    get.flush({ count: 0 });
  });

  it('should update the cart count from change-cart response', () => {
    let count = -1;
    service.cartCount$.subscribe(x => count = x);
    service.changeCart(1, 1).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/cart/items/quantity`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ productId: 1, change: 1 });
    req.flush({ quantity: 2, count: 2, cart: { items: [], grandTotal: 0, totalItems: 2 } });
    expect(count).toBe(2);
  });

  it('should refresh the cart count with a GET', () => {
    let count = -1;
    service.cartCount$.subscribe(x => count = x);
    service.refreshCartCount().subscribe();
    const req = http.expectOne(`${environment.apiUrl}/cart/count`);
    expect(req.request.method).toBe('GET');
    req.flush({ count: 5 });
    expect(count).toBe(5);
  });

  it('should update order status with a PATCH body', () => {
    service.updateOrderStatus(10, 'Preparing').subscribe();
    const req = http.expectOne(`${environment.apiUrl}/orders/10/status`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ status: 'Preparing' });
    req.flush({ message: 'ok', status: 'Preparing' });
  });

  it('should include only provided admin-products query params', () => {
    service.adminProducts(2, true).subscribe();
    const req = http.expectOne(request =>
      request.url === `${environment.apiUrl}/products`
      && request.params.get('categoryId') === '2'
      && request.params.get('isAvailable') === 'true'
    );
    expect(req.request.method).toBe('GET');
    req.flush([]);
  });

  it('should omit unavailable admin-products params', () => {
    service.adminProducts(null, null).subscribe();
    const req = http.expectOne(`${environment.apiUrl}/products`);
    expect(req.request.params.keys()).toEqual([]);
    req.flush([]);
  });

  it('should send shop page search and category params', () => {
    service.shop('cake', 3, 2).subscribe();
    const req = http.expectOne(request =>
      request.url === `${environment.apiUrl}/store/shop`
      && request.params.get('page') === '2'
      && request.params.get('search') === 'cake'
      && request.params.get('categoryId') === '3'
    );
    expect(req.request.method).toBe('GET');
    req.flush({ products: [], totalPages: 0, currentPage: 2, totalItems: 0 });
  });

  it('should send default shop params correctly', () => {
    service.shop().subscribe();
    const req = http.expectOne(request =>
      request.url === `${environment.apiUrl}/store/shop`
      && request.params.get('page') === '1'
    );
    expect(req.request.params.has('search')).toBe(false);
    expect(req.request.params.has('categoryId')).toBe(false);
    req.flush({ products: [], totalPages: 0, currentPage: 1, totalItems: 0 });
  });
});
