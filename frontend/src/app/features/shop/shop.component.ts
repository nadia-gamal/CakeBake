import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, computed, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../core/services/store.service';
import { AuthService } from '../../core/services/auth.service';
import { ShopPage } from '../../core/models/store.model';
import { ShopProduct } from '../../core/models/product.model';

@Component({
  selector: 'app-shop',
  imports: [CommonModule, FormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shop.component.html'
})
export class ShopComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  auth = inject(AuthService);
  route = inject(ActivatedRoute);
  readonly data = signal<ShopPage | null>(null);
  readonly search = signal('');
  readonly categoryId = signal<number | null>(null);
  readonly page = signal(1);
  readonly toastMessage = signal('');
  readonly alertMessage = signal('');
  readonly pageNumbers = computed(() =>
    Array.from({ length: this.data()?.totalPages || 0 }, (_, i) => i + 1)
  );

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(q => {
      this.search.set(q.get('search') || '');
      this.categoryId.set(q.get('categoryId') ? Number(q.get('categoryId')) : null);
      this.page.set(Number(q.get('page') || 1));
      this.load();
    });
  }

  load(): void {
    this.api.shop(this.search(), this.categoryId(), this.page())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(x => this.data.set(x));
  }

  filter(id: number | null): void {
    this.categoryId.set(id);
    this.page.set(1);
    this.load();
  }

  showToast(message: string): void {
    this.toastMessage.set(message);
    setTimeout(() => this.toastMessage.set(''), 2600);
  }

  change(p: ShopProduct, delta: number): void {
    this.alertMessage.set('');
    if (!this.auth.isAuthenticated()) {
      this.showToast('Please login to add products to your cart.');
      return;
    }
    if (p.cartQuantity === 0 && delta > 0) {
      this.api.addToCart(p.id, 1).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          p.cartQuantity = 1;
          this.showToast('Product added to your cart successfully.');
        },
        error: (e: HttpErrorResponse) =>
          this.alertMessage.set(e.error?.message || 'Unable to add product.')
      });
    } else {
      this.api.changeCart(p.id, delta).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: x => {
          p.cartQuantity = x.quantity;
          this.showToast(x.quantity ? 'Cart quantity updated.' : 'Product removed from cart.');
        },
        error: (e: HttpErrorResponse) =>
          this.alertMessage.set(e.error?.message || 'Unable to update cart.')
      });
    }
  }
}