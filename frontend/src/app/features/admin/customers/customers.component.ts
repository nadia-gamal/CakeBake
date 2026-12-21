import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StoreService } from '../../../core/services/store.service';
import { Customer } from '../../../core/models/admin.model';

@Component({
  selector: 'app-admin-customers',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './customers.component.html'
})
export class CustomersComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly items = signal<Customer[]>([]);

  ngOnInit(): void {
    this.api.adminCustomers().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.items.set(x));
  }
}