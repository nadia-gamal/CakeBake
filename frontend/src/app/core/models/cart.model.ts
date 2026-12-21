export interface CartItem {
  productId: number;
  productName: string;
  imageUrl: string | null;
  unitPrice: number;
  quantity: number;
  totalPrice: number;
  stockQuantity: number;
  isAvailable: boolean;
  hasStockIssue: boolean;
}

export interface Cart {
  items: CartItem[];
  grandTotal: number;
  totalItems: number;
}

export interface AddToCartResponse {
  message: string;
  cart: Cart;
  count: number;
}

export interface UpdateCartResponse extends Cart {}

export interface CartCountResponse {
  count: number;
}

export interface ChangeCartResponse {
  quantity: number;
  count: number;
  cart: Cart;
}

export interface CheckoutData {
  items: CartItem[];
  grandTotal: number;
  deliveryAddress: string;
  phoneNumber: string;
  notes: string | null;
}
