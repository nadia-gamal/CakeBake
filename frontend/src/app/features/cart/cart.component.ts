import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { StoreService } from '../../core/services/store.service';
import { Cart } from '../../core/models/cart.model';

@Component({
  selector: 'app-cart',
  imports: [CommonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cart.component.html'
})
export class CartComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly cart = signal<Cart | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.cart().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.cart.set(x));
  }

  change(id: number, n: number): void {
    this.api.changeCart(id, n).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.cart.set(x.cart));
  }

  remove(id: number): void {
    this.api.removeCart(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.cart.set(x));
  }

  hasStockIssue(): boolean {
    return this.cart()?.items.some(item => item.hasStockIssue) ?? false;
  }
}