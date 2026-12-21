import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';

@Component({
  selector: 'app-password-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [':host { display: block; }'],
  template: `
    <div class="password-field">
      <ng-content></ng-content>
      <button type="button" class="password-toggle"
              [attr.aria-label]="visible() ? 'Hide password' : 'Show password'"
              [attr.aria-pressed]="visible()"
              (click)="toggle()">
        <i class="fas" [class.fa-eye]="!visible()" [class.fa-eye-slash]="visible()"></i>
      </button>
    </div>
  `
})
export class PasswordFieldComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly visible = signal(false);

  toggle(): void {
    const input = this.host.nativeElement.querySelector('input');
    if (!input) return;
    this.visible.update(v => !v);
    input.type = this.visible() ? 'text' : 'password';
  }
}