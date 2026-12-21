import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ContactMessagesPage } from '../../../core/models/admin.model';
import { StoreService } from '../../../core/services/store.service';

@Component({
  selector: 'app-admin-contact-messages',
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './contact-messages.component.html'
})
export class ContactMessagesComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(StoreService);
  readonly page = signal(1);
  readonly pageSize = 20;
  readonly pageData = signal<ContactMessagesPage | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly expandedId = signal<number | null>(null);
  readonly confirmingDeleteId = signal<number | null>(null);
  readonly deletingId = signal<number | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
    this.api.adminContactMessages(this.page(), this.pageSize)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: data => {
          this.pageData.set(data);
          this.loading.set(false);
        },
        error: (e: HttpErrorResponse) => {
          this.loading.set(false);
          this.error.set(e.error?.message || 'Unable to load contact messages.');
        }
      });
  }

  previous(): void {
    if (this.page() > 1) {
      this.page.set(this.page() - 1);
      this.load();
    }
  }

  next(): void {
    const data = this.pageData();
    if (data && this.page() * this.pageSize < data.totalCount) {
      this.page.set(this.page() + 1);
      this.load();
    }
  }

  toggle(id: number): void {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  confirmDelete(id: number): void {
    this.confirmingDeleteId.set(id);
  }

  keepDelete(): void {
    this.confirmingDeleteId.set(null);
  }

  delete(id: number): void {
    this.deletingId.set(id);
    this.error.set('');
    this.api.deleteContactMessage(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingId.set(null);
          this.confirmingDeleteId.set(null);
          this.expandedId.set(null);
          const data = this.pageData();
          if (this.page() > 1 && data?.items.length === 1) {
            this.page.set(this.page() - 1);
          }
          this.load();
        },
        error: (e: HttpErrorResponse) => {
          this.deletingId.set(null);
          this.confirmingDeleteId.set(null);
          this.error.set(e.error?.message || 'Unable to delete this message.');
        }
      });
  }
}
