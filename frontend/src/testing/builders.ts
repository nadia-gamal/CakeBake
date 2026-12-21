import { Cart, CartItem, CheckoutData } from '../app/core/models/cart.model';
import { AdminOrderDetails, AdminOrderListItem } from '../app/core/models/order.model';
import { Product, ProductDetails, ShopProduct } from '../app/core/models/product.model';
import { ShopPage as StoreShopPage } from '../app/core/models/store.model';

export function buildCartItem(overrides: Partial<CartItem> = {}): CartItem {
  return {
    productId: 1,
    productName: 'Chocolate Cake',
    imageUrl: null,
    unitPrice: 120,
    quantity: 2,
    totalPrice: 240,
    stockQuantity: 5,
    isAvailable: true,
    hasStockIssue: false,
    ...overrides
  };
}

export function buildCart(overrides: Partial<Cart> = {}): Cart {
  return {
    items: [buildCartItem()],
    grandTotal: 240,
    totalItems: 2,
    ...overrides
  };
}

export function buildCheckoutData(overrides: Partial<CheckoutData> = {}): CheckoutData {
  return {
    items: [buildCartItem()],
    grandTotal: 240,
    deliveryAddress: '',
    phoneNumber: '',
    notes: null,
    ...overrides
  };
}

export function buildAdminOrder(
  overrides: Partial<AdminOrderDetails> = {}
): AdminOrderDetails {
  return {
    id: 10,
    orderDate: '2026-01-01T10:00:00Z',
    status: 'Pending',
    allowedNextStatuses: ['Preparing', 'Cancelled'],
    totalPrice: 240,
    deliveryAddress: 'Cairo',
    phoneNumber: '01012345678',
    notes: null,
    customerName: 'Test Customer',
    customerEmail: 'customer@example.com',
    items: [{
      productId: 1,
      productName: 'Chocolate Cake',
      imageUrl: null,
      quantity: 2,
      unitPrice: 120
    }],
    ...overrides
  };
}

export function buildAdminOrderListItem(
  overrides: Partial<AdminOrderListItem> = {}
): AdminOrderListItem {
  return {
    orderId: 10,
    customerName: 'Test Customer',
    orderDate: '2026-01-01T10:00:00Z',
    totalPrice: 240,
    status: 'Pending',
    ...overrides
  };
}

export function buildShopProduct(overrides: Partial<ShopProduct> = {}): ShopProduct {
  return {
    id: 1,
    name: 'Chocolate Cake',
    price: 120,
    imageUrl: null,
    categoryName: 'Cakes',
    cartQuantity: 0,
    isAvailable: true,
    stockQuantity: 5,
    ...overrides
  };
}

export function buildShopPage(overrides: Partial<StoreShopPage> = {}): StoreShopPage {
  return {
    categories: [],
    products: [buildShopProduct()],
    totalPages: 1,
    currentPage: 1,
    totalCount: 1,
    search: null,
    categoryId: null,
    ...overrides
  };
}

export function buildProduct(overrides: Partial<Product> = {}): Product {
  return {
    id: 1,
    name: 'Chocolate Cake',
    description: 'Chocolate',
    price: 120,
    stockQuantity: 5,
    imageUrl: null,
    isAvailable: true,
    categoryId: 1,
    category: null,
    orderItems: [],
    cartItems: [],
    ...overrides
  };
}

export function buildProductDetails(
  overrides: Partial<ProductDetails> = {}
): ProductDetails {
  return {
    product: buildProduct(),
    relatedProducts: [],
    cartQuantity: 0,
    ...overrides
  };
}
