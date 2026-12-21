import { Component, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-checkout-success',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './success.component.html'
})
export class SuccessComponent {
  private readonly destroyRef = inject(DestroyRef);
}