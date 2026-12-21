export interface Category {
  id: number;
  name: string;
  imageUrl: string | null;
  products: Product[];
}

export interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  stockQuantity: number;
  imageUrl: string | null;
  isAvailable: boolean;
  categoryId: number;
  category: Category | null;
  orderItems: unknown[];
  cartItems: unknown[];
}

export interface ShopProduct {
  id: number;
  name: string;
  price: number;
  imageUrl: string | null;
  categoryName: string | null;
  cartQuantity: number;
  isAvailable: boolean;
  stockQuantity: number;
}

export interface ProductFormValue {
  name: string;
  description: string;
  price: number;
  stockQuantity: number;
  categoryId: number;
}

export interface ProductDetails {
  product: Product;
  relatedProducts: Product[];
  cartQuantity: number;
}
