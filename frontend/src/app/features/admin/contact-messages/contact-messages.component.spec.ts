import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { StoreService } from '../../../core/services/store.service';
import { ContactMessagesComponent } from './contact-messages.component';

describe('ContactMessagesComponent', () => {
  let fixture: ComponentFixture<ContactMessagesComponent>;
  let component: ContactMessagesComponent;
  let store: {
    adminContactMessages: ReturnType<typeof vi.fn>;
    deleteContactMessage: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    store = {
      adminContactMessages: vi.fn(() => of({
        items: [{
          id: 7,
          name: 'Amina',
          email: 'amina@example.com',
          phone: '010123',
          subject: 'Birthday cake',
          message: 'Please call me.',
          sentAt: '2026-12-19T20:00:00Z'
        }],
        totalCount: 21,
        page: 1,
        pageSize: 20
      })),
      deleteContactMessage: vi.fn(() => of(undefined))
    };
    TestBed.configureTestingModule({
      imports: [ContactMessagesComponent],
      providers: [{ provide: StoreService, useValue: store }]
    });
    fixture = TestBed.createComponent(ContactMessagesComponent);
    component = fixture.componentInstance;
  });

  it('renders rows and calls the service with page and page size', () => {
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Amina');
    expect(store.adminContactMessages).toHaveBeenCalledWith(1, 20);
  });

  it('paginates next and previous', () => {
    fixture.detectChanges();
    component.next();
    expect(store.adminContactMessages).toHaveBeenLastCalledWith(2, 20);
    component.previous();
    expect(store.adminContactMessages).toHaveBeenLastCalledWith(1, 20);
  });

  it('toggles and renders the full message as text', () => {
    fixture.detectChanges();
    component.toggle(7);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Please call me.');
  });

  it('requires a second delete click and Keep sends nothing', () => {
    fixture.detectChanges();
    component.confirmDelete(7);
    fixture.detectChanges();
    expect(store.deleteContactMessage).not.toHaveBeenCalled();
    component.keepDelete();
    expect(store.deleteContactMessage).not.toHaveBeenCalled();
  });

  it('deletes only after confirmation and reloads', () => {
    fixture.detectChanges();
    component.confirmDelete(7);
    component.delete(7);
    expect(store.deleteContactMessage).toHaveBeenCalledWith(7);
  });

  it('shows a failed delete request and empty state', () => {
    store.deleteContactMessage.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 404,
      error: { message: 'Message not found.' }
    })));
    fixture.detectChanges();
    component.confirmDelete(7);
    component.delete(7);
    fixture.detectChanges();
    expect(component.error()).toBe('Message not found.');

    store.adminContactMessages.mockReturnValue(of({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 20
    }));
    component.load();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No messages yet.');
  });
});
