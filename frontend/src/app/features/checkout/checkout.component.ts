import { Component, OnInit, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { StoreService } from '../../core/services/store.service';
import { PlaceOrderRequest } from '../../core/models/order.model';
import { isValidPhone, normalizePhone } from '../../core/utils/phone';
import { CheckoutData } from '../../core/models/cart.model';

@Component({
  selector: 'app-checkout',
  imports: [FormsModule, DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './checkout.component.html'
})
export class CheckoutComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  router = inject(Router);
  readonly data = signal<CheckoutData | null>(null);
  form = {
    deliveryAddress: '',
    phoneNumber: '',
    notes: ''
  };
  readonly error = signal('');

  ngOnInit() {
    this.api.checkout().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(x => {
      this.data.set(x);
      if (!x.items?.length) {
        this.router.navigate(['/cart']);
      }
    });
  }

  submit() {
    this.error.set('');

    const phoneNumber = normalizePhone(this.form.phoneNumber);
    if (!isValidPhone(phoneNumber)) {
      this.error.set('Please enter a valid phone number.');
      return;
    }

    const request: PlaceOrderRequest = {
      deliveryAddress: this.form.deliveryAddress,
      phoneNumber,
      notes: this.form.notes.trim() ? this.form.notes : null
    };

    this.api.placeOrder(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.router.navigate(['/checkout/success']),
      error: (e: HttpErrorResponse) => this.error.set(e.error?.message || 'Unable to place order.')
    });
  }
}