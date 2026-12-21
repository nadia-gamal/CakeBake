export type OrderStatus =
  | 'Pending'
  | 'Preparing'
  | 'OutForDelivery'
  | 'Delivered'
  | 'Cancelled';

export type AdminOrderStatus = OrderStatus;

export interface AdminOrderListItem {
  orderId: number;
  customerName: string;
  orderDate: string;
  totalPrice: number;
  status: OrderStatus;
}

export interface AdminOrderItem {
  productId: number;
  productName: string;
  imageUrl: string | null;
  quantity: number;
  unitPrice: number;
}

export interface AdminOrderDetails {
  id: number;
  orderDate: string;
  status: OrderStatus;
  allowedNextStatuses: OrderStatus[];
  totalPrice: number;
  deliveryAddress: string;
  phoneNumber: string;
  notes: string | null;
  customerName: string;
  customerEmail: string | null;
  items: AdminOrderItem[];
}

export interface UpdateOrderStatusRequest {
  status: OrderStatus;
}

export interface UpdateOrderStatusResponse {
  message: string;
  status: OrderStatus;
}

export interface PlaceOrderRequest {
  deliveryAddress: string;
  phoneNumber: string;
  notes: string | null;
}

export interface CustomerOrderItem {
  productName: string;
  imageUrl: string | null;
  quantity: number;
  unitPrice: number;
  total: number;
}

export interface CustomerOrderListItem {
  id: number;
  orderDate: string;
  totalPrice: number;
  status: OrderStatus;
  deliveryAddress: string;
  phoneNumber: string;
  notes: string | null;
  items: CustomerOrderItem[];
}
