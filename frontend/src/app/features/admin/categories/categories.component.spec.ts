import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../../core/services/store.service';
import { CategoriesComponent } from './categories.component';

describe('CategoriesComponent', () => {
  let fixture: ComponentFixture<CategoriesComponent>;
  let component: CategoriesComponent;
  let store: {
    categories: ReturnType<typeof vi.fn>;
    saveCategory: ReturnType<typeof vi.fn>;
    deleteCategory: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    store = {
      categories: vi.fn(() => of([{ id: 1, name: 'Cakes' }])),
      saveCategory: vi.fn(() => of({ message: 'ok' })),
      deleteCategory: vi.fn(() => of(undefined))
    };
    TestBed.configureTestingModule({
      imports: [CategoriesComponent],
      providers: [{ provide: StoreService, useValue: store }]
    });
    fixture = TestBed.createComponent(CategoriesComponent);
    component = fixture.componentInstance;
  });

  it('requires inline confirmation before deleting', () => {
    fixture.detectChanges();
    component.remove(1);
    fixture.detectChanges();
    expect(store.deleteCategory).not.toHaveBeenCalled();
    component.keepDelete();
    expect(store.deleteCategory).not.toHaveBeenCalled();
    component.remove(1);
    component.delete(1);
    expect(store.deleteCategory).toHaveBeenCalledWith(1);
  });

  it('clears the category input after a successful save', () => {
    fixture.detectChanges();
    const input = (fixture.nativeElement as HTMLElement).querySelector('input[name="name"]') as HTMLInputElement;
    input.value = 'Wedding Cakes';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    component.save();
    fixture.detectChanges();
    expect(input.value).toBe('');
  });
});
