import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StoreService } from '../../../core/services/store.service';
import { AdminNotification, DashboardStats } from '../../../core/models/admin.model';

@Component({
  selector: 'app-admin-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard.component.html'
})
export class DashboardComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly data = signal<DashboardStats | null>(null);
  readonly notifications = signal<AdminNotification[]>([]);

  ngOnInit(): void {
    this.api.adminDashboard().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.data.set(x));
    this.api.notifications().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.notifications.set(x));
  }
}