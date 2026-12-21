import { Category, Product, ShopProduct } from './product.model';

export interface HomeData {
  featuredProducts: ShopProduct[];
  bestSellers: Product[];
  newArrivals: Product[];
  categories: Category[];
}

export interface ShopPage {
  categories: Category[];
  products: ShopProduct[];
  currentPage: number;
  totalPages: number;
  totalCount: number;
  search: string | null;
  categoryId: number | null;
}
