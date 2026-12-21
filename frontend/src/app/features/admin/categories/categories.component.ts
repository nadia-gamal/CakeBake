import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../../core/services/store.service';
import { Category } from '../../../core/models/product.model';

@Component({
  selector: 'app-admin-categories',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './categories.component.html'
})
export class CategoriesComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly items = signal<Category[]>([]);
  readonly name = signal('');
  readonly editingId = signal<number | undefined>(undefined);
  readonly error = signal('');
  readonly confirmingDeleteId = signal<number | null>(null);
  readonly deletingId = signal<number | null>(null);

  ngOnInit(): void { this.load(); }

  load(): void {
    this.api.categories().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => this.items.set(x));
  }

  edit(c: Category): void {
    this.editingId.set(c.id);
    this.name.set(c.name);
  }

  save(): void {
    this.api.saveCategory({ name: this.name() }, this.editingId()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.name.set('');
        this.editingId.set(undefined);
        this.load();
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || 'Unable to create category.')
    });
  }

  remove(id: number): void {
    this.confirmingDeleteId.set(id);
  }

  keepDelete(): void {
    this.confirmingDeleteId.set(null);
  }

  delete(id: number): void {
    this.deletingId.set(id);
    this.api.deleteCategory(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.confirmingDeleteId.set(null);
        this.load();
      },
      error: (e: HttpErrorResponse) => {
        this.deletingId.set(null);
        this.confirmingDeleteId.set(null);
        this.error.set(e.error?.message || 'Category cannot be deleted.');
      }
    });
  }
}