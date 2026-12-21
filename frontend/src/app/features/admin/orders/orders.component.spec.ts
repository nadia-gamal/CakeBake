import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { of, Subject, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../../core/services/store.service';
import { buildAdminOrder, buildAdminOrderListItem } from '../../../../testing/builders';
import { OrdersComponent as AdminOrdersComponent } from './orders.component';

describe('AdminOrdersComponent', () => {
  let fixture: ComponentFixture<AdminOrdersComponent>;
  let component: AdminOrdersComponent;
  let store: {
    adminOrders: ReturnType<typeof vi.fn>;
    adminOrder: ReturnType<typeof vi.fn>;
    updateOrderStatus: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    store = {
      adminOrders: vi.fn(() => of([buildAdminOrderListItem()])),
      adminOrder: vi.fn(() => of(buildAdminOrder())),
      updateOrderStatus: vi.fn(() => of({ message: 'Status updated.', status: 'Preparing' }))
    };
    TestBed.configureTestingModule({
      imports: [AdminOrdersComponent],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({})) }
        },
        { provide: StoreService, useValue: store }
      ]
    });
    fixture = TestBed.createComponent(AdminOrdersComponent);
    component = fixture.componentInstance;
  });

  it('should render only allowed next status buttons and status badge', () => {
    fixture.detectChanges();
    component.details(10);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Preparing');
    expect(text).toContain('Cancel');
  });

  it('should show final text and no status buttons when allowedNextStatuses is empty', () => {
    store.adminOrder.mockReturnValue(of(buildAdminOrder({ allowedNextStatuses: [] })));
    fixture.detectChanges();
    component.details(10);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('This order is final, no further changes.');
  });

  it('should call updateOrderStatus once and reload order and list for Preparing', () => {
    fixture.detectChanges();
    component.details(10);
    component.requestStatus('Preparing');
    expect(store.updateOrderStatus).toHaveBeenCalledTimes(1);
    expect(store.updateOrderStatus).toHaveBeenCalledWith(10, 'Preparing');
    expect(store.adminOrder).toHaveBeenCalled();
    expect(store.adminOrders).toHaveBeenCalled();
  });

  it('should require inline cancellation confirmation and Keep order sends no request', () => {
    fixture.detectChanges();
    component.details(10);
    component.requestStatus('Cancelled');
    fixture.detectChanges();
    expect(component.cancelConfirmation()).toBe(true);
    expect(store.updateOrderStatus).not.toHaveBeenCalled();
    component.keepOrder();
    fixture.detectChanges();
    expect(component.cancelConfirmation()).toBe(false);
  });

  it('should send exactly one cancellation after confirmation', () => {
    fixture.detectChanges();
    component.details(10);
    component.requestStatus('Cancelled');
    component.requestStatus('Cancelled');
    expect(store.updateOrderStatus).toHaveBeenCalledTimes(1);
  });

  it('should prevent double requests while Preparing is loading', () => {
    store.updateOrderStatus.mockReturnValue(new Subject<{ message: string; status: 'Preparing' }>());
    fixture.detectChanges();
    component.details(10);
    component.requestStatus('Preparing');
    component.requestStatus('Preparing');
    expect(store.updateOrderStatus).toHaveBeenCalledTimes(1);
  });

  it('should keep the 409 message and reload allowed next statuses after a status conflict', () => {
    store.updateOrderStatus.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { message: 'Order changed by another user.' }
    })));
    store.adminOrder.mockReturnValue(of(buildAdminOrder({
      allowedNextStatuses: ['Cancelled']
    })));
    fixture.detectChanges();
    component.details(10);
    component.requestStatus('Preparing');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Order changed by another user.');
    expect(store.adminOrder).toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Cancel');
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Preparing');
  });

  it('should re-render changed order arrays without stale rows', () => {
    fixture.detectChanges();
    component.items.set([
      buildAdminOrderListItem({ orderId: 1, customerName: 'First Customer' }),
      buildAdminOrderListItem({ orderId: 2, customerName: 'Second Customer' })
    ]);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('First Customer');
    expect(text).toContain('Second Customer');
  });
});
