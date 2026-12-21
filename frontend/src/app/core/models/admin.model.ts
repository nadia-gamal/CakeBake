export interface DashboardStats {
  productsCount: number;
  categoriesCount: number;
  ordersCount: number;
  usersCount: number;
  outOfStockCount: number;
  pendingOrders: number;
}

export interface Customer {
  id: string;
  fullName: string;
  email: string | null;
  imageUrl: string | null;
  ordersCount: number;
}

export interface AdminNotification {
  orderId: number;
  customerName: string;
  status: string;
  orderDate: string;
}

export interface ContactRequest {
  name: string;
  email: string;
  phone: string | null;
  subject: string;
  message: string;
}

export interface ContactResponse {
  message: string;
}

export interface AdminSettingsProfile {
  fullName: string;
  email: string;
  currentImage: string | null;
}

export interface SaveCategoryRequest {
  name: string;
  id?: number;
}

export interface ContactMessageItem {
  id: number;
  name: string;
  email: string;
  phone: string | null;
  subject: string;
  message: string;
  sentAt: string;
}

export interface ContactMessagesPage {
  items: ContactMessageItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}
