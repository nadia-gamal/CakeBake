import { Component, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
@Component({selector:'app-footer',standalone:true,changeDetection: ChangeDetectionStrategy.OnPush,
templateUrl:'./footer.component.html'}) export class FooterComponent {
  private readonly destroyRef = inject(DestroyRef);
  year=new Date().getFullYear();
}
