import { Component, inject, OnInit, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
 import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, NavigationEnd } from '@angular/router';
import { filter, fromEvent } from 'rxjs';
import { AuthService } from '../../../core/services/auth.service';
import { StoreService } from '../../../core/services/store.service';
@Component({
    selector: 'app-header', imports: [FormsModule, RouterLink, RouterLinkActive], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './header.component.html'
})
export class HeaderComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  auth = inject(AuthService); store = inject(StoreService); router = inject(Router);
  readonly cartCount = signal(0); readonly searchTerm = signal('');
  readonly isSticky = signal(false);
  readonly menuOpen = signal(false);
  get user() { return this.auth.user(); }
  ngOnInit() {
    this.updateSticky();
    fromEvent(window, 'scroll', { passive: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.updateSticky());
    this.store.cartCount$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(n => this.cartCount.set(n));
    if (this.auth.isAuthenticated()) {
      this.store.refreshCartCount().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ error: () => this.cartCount.set(0) });
    }
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        window.scrollTo({ top: 0, left: 0, behavior: 'auto' });
        this.updateSticky();
        this.menuOpen.set(false);
        if (this.auth.isAuthenticated()) {
          this.store.refreshCartCount().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ error: () => this.cartCount.set(0) });
        } else {
          this.cartCount.set(0);
        }
        this.searchTerm.set('');
      });
  }
  private updateSticky(): void {
    this.isSticky.set(window.scrollY > 0);
  }
  toggleMenu() { this.menuOpen.update(v => !v); }
  search() { const term = this.searchTerm().trim(); this.router.navigate(['/shop'], { queryParams: { search: term || null, page: 1 } }); }
  logout() {
    this.auth.signOut().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      complete: () => {
        this.cartCount.set(0);
        this.searchTerm.set('');
        void this.router.navigate(['/']);
      }
    });
  }
}
