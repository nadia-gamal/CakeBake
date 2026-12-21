import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal, ViewChild, ElementRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../../core/services/store.service';
import { Category, Product, ProductFormValue } from '../../../core/models/product.model';

@Component({
  selector: 'app-admin-products',
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './products.component.html'
})
export class ProductsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly items = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly form = signal<ProductFormValue>({
    name: '',
    description: '',
    price: 0,
    stockQuantity: 0,
    categoryId: 0
  });
  readonly file = signal<File | undefined>(undefined);
  @ViewChild('productImage') productImage?: ElementRef<HTMLInputElement>;
  readonly editingId = signal<number | undefined>(undefined);
  filterCategory: number | null = null;
  filterAvailability: boolean | null = null;
  readonly error = signal('');
  readonly confirmingDeleteId = signal<number | null>(null);
  readonly deletingId = signal<number | null>(null);

  ngOnInit(): void {
    this.load();
    this.api.categories().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.categories.set(x));
  }

  load(): void {
    this.api.adminProducts(this.filterCategory, this.filterAvailability)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(x => this.items.set(x));
  }

  select(e: Event): void {
    const f = (e.target as HTMLInputElement).files?.[0];
    if (f) this.file.set(f);
  }

  edit(p: Product): void {
    this.editingId.set(p.id);
    this.form.set({
      name: p.name,
      description: p.description,
      price: p.price,
      stockQuantity: p.stockQuantity,
      categoryId: p.categoryId
    });
  }

  save(): void {
    const d = new FormData();
    Object.entries(this.form()).forEach(([k, v]) =>
      d.append(k[0].toUpperCase() + k.slice(1), String(v))
    );
    if (this.file()) d.append('Image', this.file() as File);
    if (this.editingId()) d.append('Id', String(this.editingId()));
    this.api.saveProduct(d, this.editingId()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.form.set({
          name: '',
          description: '',
          price: 0,
          stockQuantity: 0,
          categoryId: 0
        });
        this.file.set(undefined);
        if (this.productImage) this.productImage.nativeElement.value = '';
        this.editingId.set(undefined);
        this.load();
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to save product.')
    });
  }

  remove(id: number): void {
    this.confirmingDeleteId.set(id);
  }

  keepDelete(): void {
    this.confirmingDeleteId.set(null);
  }

  delete(id: number): void {
    this.deletingId.set(id);
    this.api.deleteProduct(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.confirmingDeleteId.set(null);
        this.load();
      },
      error: (e: HttpErrorResponse) => {
        this.deletingId.set(null);
        this.confirmingDeleteId.set(null);
        this.error.set(e.error?.message || 'Unable to delete this product.');
      }
    });
  }
}