import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { StoreService } from '../../core/services/store.service';
import { CustomerOrderListItem } from '../../core/models/order.model';

@Component({
  selector: 'app-orders',
  imports: [CommonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './orders.component.html'
})
export class OrdersComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly orders = signal<CustomerOrderListItem[]>([]);

  ngOnInit(): void {
    this.api.myOrders().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.orders.set(x));
  }
}