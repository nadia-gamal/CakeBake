import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../../core/services/store.service';
import { buildProduct } from '../../../../testing/builders';
import { ProductsComponent } from './products.component';

describe('ProductsComponent', () => {
  let fixture: ComponentFixture<ProductsComponent>;
  let component: ProductsComponent;
  let store: {
    adminProducts: ReturnType<typeof vi.fn>;
    categories: ReturnType<typeof vi.fn>;
    saveProduct: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    store = {
      adminProducts: vi.fn(() => of([buildProduct()])),
      categories: vi.fn(() => of([])),
      saveProduct: vi.fn(() => of({ message: 'ok' })),
      deleteProduct: vi.fn(() => of(undefined))
    };
    TestBed.configureTestingModule({
      imports: [ProductsComponent],
      providers: [{ provide: StoreService, useValue: store }]
    });
    fixture = TestBed.createComponent(ProductsComponent);
    component = fixture.componentInstance;
  });

  it('requires inline confirmation before deleting', () => {
    fixture.detectChanges();
    component.remove(1);
    fixture.detectChanges();
    expect(store.deleteProduct).not.toHaveBeenCalled();
    component.keepDelete();
    expect(store.deleteProduct).not.toHaveBeenCalled();
    component.remove(1);
    component.delete(1);
    expect(store.deleteProduct).toHaveBeenCalledWith(1);
  });

  it('clears product form inputs after a successful save', () => {
    fixture.detectChanges();
    component.form().name = 'Chocolate Cake';
    component.form().description = 'Chocolate';
    component.form().price = 250;
    component.form().stockQuantity = 5;
    component.form().categoryId = 2;
    fixture.detectChanges();
    component.save();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect((element.querySelector('input[name="name"]') as HTMLInputElement).value).toBe('');
    expect((element.querySelector('textarea[name="description"]') as HTMLTextAreaElement).value).toBe('');
  });
});
