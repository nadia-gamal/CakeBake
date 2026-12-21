import { Component, inject, ChangeDetectionStrategy, DestroyRef, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { StoreService } from '../../core/services/store.service';
import { ContactRequest } from '../../core/models/admin.model';

@Component({
  selector: 'app-contact',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './contact.component.html'
})
export class ContactComponent {
  private readonly destroyRef = inject(DestroyRef);
  api = inject(StoreService);
  readonly form = signal<ContactRequest>({
    name: '',
    email: '',
    phone: null,
    subject: '',
    message: ''
  });
  readonly message = signal('');
  readonly error = signal('');

  submit(): void {
    this.api.contact(this.form()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: x => {
        this.message.set(x.message);
        this.form.set({
          name: '',
          email: '',
          phone: null,
          subject: '',
          message: ''
        });
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(e.error?.message || e.error?.title || 'Unable to send your message.')
    });
  }
}