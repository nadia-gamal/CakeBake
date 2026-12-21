import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdminOrderDetails,
  AdminOrderListItem,
  OrderStatus,
  PlaceOrderRequest,
  UpdateOrderStatusRequest,
  UpdateOrderStatusResponse
} from '../models/order.model';
import {
  AddToCartResponse,
  Cart,
  CartCountResponse,
  ChangeCartResponse,
  CheckoutData
} from '../models/cart.model';
import { Category, Product, ProductDetails } from '../models/product.model';
import { HomeData, ShopPage } from '../models/store.model';
import { Profile, UpdateProfileResponse } from '../models/profile.model';
import {
  AdminNotification,
  AdminSettingsProfile,
  ContactMessagesPage,
  ContactRequest,
  ContactResponse,
  Customer,
  DashboardStats,
  SaveCategoryRequest
} from '../models/admin.model';
import { CustomerOrderListItem } from '../models/order.model';

@Injectable({ providedIn: 'root' })
export class StoreService {
  private http = inject(HttpClient);
  private base = environment.apiUrl;
  private countSubject = new BehaviorSubject<number>(0);
  cartCount$ = this.countSubject.asObservable();

  resetCartCount(): void {
    this.countSubject.next(0);
  }

  refreshCartCount(): Observable<CartCountResponse> {
    return this.http.get<CartCountResponse>(this.base + '/cart/count')
      .pipe(tap(x => this.countSubject.next(x.count)));
  }

  home(): Observable<HomeData> {
    return this.http.get<HomeData>(this.base + '/store/home');
  }

  shop(search = '', categoryId: number | null = null, page = 1): Observable<ShopPage> {
    let params = new HttpParams().set('page', page);
    if (search) params = params.set('search', search);
    if (categoryId) params = params.set('categoryId', categoryId);
    return this.http.get<ShopPage>(this.base + '/store/shop', { params });
  }

  product(id: number): Observable<ProductDetails> {
    return this.http.get<ProductDetails>(this.base + '/products/' + id);
  }

  categories(): Observable<Category[]> {
    return this.http.get<Category[]>(this.base + '/categories');
  }

  cart(): Observable<Cart> {
    return this.http.get<Cart>(this.base + '/cart');
  }

  addToCart(productId: number, quantity = 1): Observable<AddToCartResponse> {
    return this.http.post<AddToCartResponse>(
      this.base + '/cart/items',
      { productId, quantity }
    ).pipe(tap(x => this.countSubject.next(x.count)));
  }

  updateCart(productId: number, quantity: number): Observable<Cart> {
    return this.http.put<Cart>(this.base + '/cart/items', { productId, quantity })
      .pipe(tap(() => this.refreshCartCount().subscribe()));
  }

  changeCart(productId: number, change: number): Observable<ChangeCartResponse> {
    return this.http.patch<ChangeCartResponse>(
      this.base + '/cart/items/quantity',
      { productId, change }
    ).pipe(tap(x => this.countSubject.next(x.count)));
  }

  removeCart(productId: number): Observable<Cart> {
    return this.http.delete<Cart>(this.base + '/cart/items/' + productId)
      .pipe(tap(() => this.refreshCartCount().subscribe()));
  }

  checkout(): Observable<CheckoutData> {
    return this.http.get<CheckoutData>(this.base + '/orders/checkout');
  }

  placeOrder(data: PlaceOrderRequest): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(this.base + '/orders', data)
      .pipe(tap(() => this.countSubject.next(0)));
  }

  myOrders(): Observable<CustomerOrderListItem[]> {
    return this.http.get<CustomerOrderListItem[]>(this.base + '/orders/mine');
  }

  contact(data: ContactRequest): Observable<ContactResponse> {
    return this.http.post<ContactResponse>(this.base + '/contact', data);
  }

  profile(): Observable<Profile> {
    return this.http.get<Profile>(this.base + '/profile');
  }

  updateProfile(data: FormData): Observable<UpdateProfileResponse> {
    return this.http.put<UpdateProfileResponse>(this.base + '/profile', data);
  }

  adminDashboard(): Observable<DashboardStats> {
    return this.http.get<DashboardStats>(this.base + '/admin/dashboard');
  }

  adminCustomers(): Observable<Customer[]> {
    return this.http.get<Customer[]>(this.base + '/admin/customers');
  }

  adminOrders() { return this.http.get<AdminOrderListItem[]>(this.base + '/orders'); }
  adminOrder(id: number): Observable<AdminOrderDetails> {
    return this.http.get<AdminOrderDetails>(this.base + '/orders/' + id);
  }
  updateOrderStatus(id: number, status: OrderStatus): Observable<UpdateOrderStatusResponse> {
    const body: UpdateOrderStatusRequest = { status };
    return this.http.patch<UpdateOrderStatusResponse>(
      `${this.base}/orders/${id}/status`,
      body
    );
  }

  notifications(): Observable<AdminNotification[]> {
    return this.http.get<AdminNotification[]>(this.base + '/admin/notifications');
  }

  adminContactMessages(page: number, pageSize: number): Observable<ContactMessagesPage> {
    const params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);
    return this.http.get<ContactMessagesPage>(
      this.base + '/admin/contact-messages',
      { params }
    );
  }

  deleteContactMessage(id: number): Observable<void> {
    return this.http.delete<void>(this.base + '/admin/contact-messages/' + id);
  }

  adminProducts(
    categoryId?: number | null,
    isAvailable?: boolean | null
  ): Observable<Product[]> {
    let params = new HttpParams();
    if (categoryId) params = params.set('categoryId', categoryId);
    if (isAvailable !== undefined && isAvailable !== null) {
      params = params.set('isAvailable', isAvailable);
    }
    return this.http.get<Product[]>(this.base + '/products', { params });
  }

  saveProduct(
    data: FormData,
    id?: number
  ): Observable<{ message: string }> {
    if (id) {
      return this.http.put<{ message: string }>(
        this.base + '/products/' + id,
        data
      );
    }
    return this.http.post<{ message: string }>(this.base + '/products', data);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(this.base + '/products/' + id);
  }

  saveCategory(
    data: SaveCategoryRequest,
    id?: number
  ): Observable<{ message: string }> {
    if (id) {
      return this.http.put<{ message: string }>(
        this.base + '/categories/' + id,
        { ...data, id }
      );
    }
    return this.http.post<{ message: string }>(this.base + '/categories', data);
  }

  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(this.base + '/categories/' + id);
  }

  adminSettings(): Observable<AdminSettingsProfile> {
    return this.http.get<AdminSettingsProfile>(this.base + '/admin/settings');
  }

  updateAdminSettings(data: FormData): Observable<UpdateProfileResponse> {
    return this.http.put<UpdateProfileResponse>(
      this.base + '/admin/settings',
      data
    );
  }
}
