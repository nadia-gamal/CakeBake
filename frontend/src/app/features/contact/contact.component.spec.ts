import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../core/services/store.service';
import { ContactComponent } from './contact.component';

describe('ContactComponent', () => {
  let fixture: ComponentFixture<ContactComponent>;
  let component: ContactComponent;
  let store: { contact: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    store = { contact: vi.fn(() => of({ message: 'Message sent.' })) };
    TestBed.configureTestingModule({
      imports: [ContactComponent],
      providers: [{ provide: StoreService, useValue: store }]
    });
    fixture = TestBed.createComponent(ContactComponent);
    component = fixture.componentInstance;
  });

  it('should show a success message and clear the form', () => {
    const submitted = {
      name: 'Test',
      email: 'test@example.com',
      phone: '01012345678',
      subject: 'Hello',
      message: 'Message'
    };
    component.form.set(submitted);
    component.submit();
    fixture.detectChanges();
    expect(store.contact).toHaveBeenCalledWith(submitted);
    expect(component.message()).toBe('Message sent.');
    expect(component.form().name).toBe('');
  });

  it('should show the backend error message on submission failure', () => {
    store.contact.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Invalid contact details.' }
    })));
    component.submit();
    fixture.detectChanges();
    expect(component.error()).toBe('Invalid contact details.');
  });

  it('should render required contact controls', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('[required]').length).toBeGreaterThan(0);
  });

  it('clears all rendered fields after a successful submission', () => {
    fixture.detectChanges();
    component.form.set({
      name: 'Test',
      email: 'test@example.com',
      phone: '01012345678',
      subject: 'Hello',
      message: 'Message'
    });
    fixture.detectChanges();
    component.submit();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect((element.querySelector('input[name="name"]') as HTMLInputElement).value).toBe('');
    expect((element.querySelector('input[name="email"]') as HTMLInputElement).value).toBe('');
    expect((element.querySelector('textarea[name="message"]') as HTMLTextAreaElement).value).toBe('');
  });
});
