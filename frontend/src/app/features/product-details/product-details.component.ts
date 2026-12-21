import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../core/services/store.service';
import { AuthService } from '../../core/services/auth.service';
import { ProductDetails } from '../../core/models/product.model';

@Component({
  selector: 'app-product-details',
  imports: [CommonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-details.component.html'
})
export class ProductDetailsComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  route = inject(ActivatedRoute);
  api = inject(StoreService);
  auth = inject(AuthService);
  readonly data = signal<ProductDetails | null>(null);
  readonly quantity = signal(1);
  readonly toastMessage = signal('');

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(p => {
      const id = Number(p.get('id'));
      this.api.product(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => {
        this.data.set(x);
        this.quantity.set(x.cartQuantity || 1);
      });
    });
  }

  showToast(message: string): void {
    this.toastMessage.set(message);
    setTimeout(() => this.toastMessage.set(''), 2600);
  }

    get shareUrl(): string {
    return encodeURIComponent(location.href);
  }

  copyLink(): void {
    navigator.clipboard.writeText(location.href).then(() => this.showToast('Link copied.'));
  }

  change(n: number): void {
    this.quantity.set(Math.max(
      1,
      Math.min(this.data()?.product.stockQuantity || 1, this.quantity() + n)
    ));
  }

  add(): void {
    if (!this.auth.isAuthenticated()) {
      this.showToast('Please login first.');
      return;
    }
    const current = this.data();
    if (!current) return;
    if (current.cartQuantity > 0) {
      this.api.updateCart(current.product.id, this.quantity()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          const latest = this.data();
          if (latest) {
            latest.cartQuantity = this.quantity();
            this.data.set({ ...latest });
          }
          this.showToast('Cart updated successfully.');
        },
        error: (e: HttpErrorResponse) =>
          this.showToast(e.error?.message || 'Unable to update cart.')
      });
    } else {
      this.api.addToCart(current.product.id, this.quantity()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          const latest = this.data();
          if (latest) {
            latest.cartQuantity = this.quantity();
            this.data.set({ ...latest });
          }
          this.showToast('Cart updated successfully.');
        },
        error: (e: HttpErrorResponse) =>
          this.showToast(e.error?.message || 'Unable to update cart.')
      });
    }
  }
}