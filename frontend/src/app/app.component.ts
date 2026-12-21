import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterOutlet, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs';
import { HeaderComponent } from './shared/components/header/header.component';
import { FooterComponent } from './shared/components/footer/footer.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, HeaderComponent, FooterComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '@if (showShell()) {<app-header></app-header>}<main><router-outlet></router-outlet></main>@if (showShell()) {<app-footer></app-footer>}'
})
export class AppComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  readonly showShell = signal(true);

  constructor() {
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        const url = this.router.url;
        const authPage = ['/login', '/register', '/verify-otp', '/forgot-password', '/reset-password']
          .some(p => url.startsWith(p));
        this.showShell.set(!authPage && !url.startsWith('/admin'));
      });
  }
}
