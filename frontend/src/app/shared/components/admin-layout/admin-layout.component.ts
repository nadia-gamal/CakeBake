import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, computed, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { StoreService } from '../../../core/services/store.service';
import { AdminNotification } from '../../../core/models/admin.model';

@Component({
  selector: 'app-admin-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admin-layout.component.html'
})
export class AdminLayoutComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  store = inject(StoreService);
  router = inject(Router);
  readonly notifications = signal<AdminNotification[]>([]);
  readonly notificationsOpen = signal(false);
  readonly sidebarCollapsed = signal(false);

  get user() { return this.auth.user(); }

  readonly hasPendingNotifications = computed(() =>
    this.notifications().some(n => n.status === 'Pending')
  );

  ngOnInit(): void {
    this.store.notifications().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.notifications.set(x));
  }

  toggleSidebar(): void {
    this.sidebarCollapsed.set(!this.sidebarCollapsed());
  }

  logout(): void {
    this.auth.signOut().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      complete: () => void this.router.navigate(['/login'])
    });
  }
}
