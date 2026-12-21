import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../core/services/store.service';
import { AuthService } from '../../core/services/auth.service';
import { HomeData } from '../../core/models/store.model';
import { ShopProduct } from '../../core/models/product.model';

@Component({
  selector: 'app-home',
  imports: [CommonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.component.html'
})
export class HomeComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  auth = inject(AuthService);
  readonly data = signal<HomeData | null>(null);
  readonly loading = signal(true);
  readonly toastMessage = signal('');

  ngOnInit(): void {
    this.api.home().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.data.set(x);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  showToast(message: string): void {
    this.toastMessage.set(message);
    setTimeout(() => this.toastMessage.set(''), 2600);
  }

  change(p: ShopProduct, delta: number): void {
    if (!this.auth.isAuthenticated()) {
      location.href = '/login';
      return;
    }
    if (p.cartQuantity === 0 && delta > 0) {
      this.api.addToCart(p.id, 1).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          p.cartQuantity = Math.min(1, p.stockQuantity);
          this.showToast('Product added to your cart successfully.');
        },
        error: (e: HttpErrorResponse) =>
          this.showToast(e.error?.message || 'Unable to add this product.')
      });
    } else {
      this.api.changeCart(p.id, delta).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: x => {
          p.cartQuantity = x.quantity;
          this.showToast('Cart quantity updated.');
        },
        error: (e: HttpErrorResponse) =>
          this.showToast(e.error?.message || 'Unable to update cart.')
      });
    }
  }
}