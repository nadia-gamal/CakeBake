import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StoreService } from '../../../core/services/store.service';
import { AdminOrderDetails, AdminOrderListItem, OrderStatus } from '../../../core/models/order.model';

@Component({
  selector: 'app-admin-orders',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './orders.component.html'
})
export class OrdersComponent implements OnInit {
  api = inject(StoreService);
  route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  readonly items = signal<AdminOrderListItem[]>([]);
  readonly selected = signal<AdminOrderDetails | null>(null);
  readonly statusLoading = signal<OrderStatus | null>(null);
  readonly cancelConfirmation = signal(false);
  readonly successMessage = signal('');
  readonly statusError = signal('');

  ngOnInit() {
    this.reloadList();
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(p => {
      const id = Number(p.get('orderId'));
      if (id) {
        this.details(id);
      }
    });
  }

  details(id: number, preserveStatusError = false) {
    this.api.adminOrder(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(x => {
        this.selected.set(x);
        this.cancelConfirmation.set(false);
        if (!preserveStatusError) {
          this.statusError.set('');
        }
      });
  }

  reloadList() {
    this.api.adminOrders()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(x => this.items.set(x));
  }

  statusBadgeClass(status: OrderStatus): string {
    switch (status) {
      case 'Pending':
        return 'text-bg-secondary';
      case 'Preparing':
        return 'text-bg-info';
      case 'OutForDelivery':
        return 'text-bg-primary';
      case 'Delivered':
        return 'text-bg-success';
      case 'Cancelled':
        return 'text-bg-danger';
    }
  }

  statusLabel(status: OrderStatus): string {
    return status === 'OutForDelivery' ? 'Out for delivery' : status;
  }

  requestStatus(status: OrderStatus) {
    if (this.statusLoading() || !this.selected()) {
      return;
    }

    if (status === 'Cancelled' && !this.cancelConfirmation()) {
      this.cancelConfirmation.set(true);
      this.statusError.set('');
      return;
    }

    const id = this.selected()?.id;
    if (!id) return;
    this.statusLoading.set(status);
    this.cancelConfirmation.set(false);
    this.successMessage.set('');
    this.statusError.set('');

    this.api.updateOrderStatus(id, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: response => {
          this.statusLoading.set(null);
          this.successMessage.set(response.message);
          this.details(id);
          this.reloadList();
        },
        error: (error: HttpErrorResponse) => {
          this.statusLoading.set(null);
          this.statusError.set(error.error?.message
            || 'Unable to update order status.');
          if (error.status === 409) {
            this.details(id, true);
          }
        }
      });
  }

  keepOrder() {
    this.cancelConfirmation.set(false);
  }

  closeSelected() {
    this.selected.set(null);
    this.cancelConfirmation.set(false);
    this.successMessage.set('');
    this.statusError.set('');
  }
}
