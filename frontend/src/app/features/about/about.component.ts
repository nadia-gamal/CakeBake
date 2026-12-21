import{Component, ChangeDetectionStrategy, DestroyRef, inject}from'@angular/core';import{RouterLink}from'@angular/router';@Component({
    selector: 'app-about', imports: [RouterLink], changeDetection: ChangeDetectionStrategy.OnPush,
 templateUrl: './about.component.html'
})export class AboutComponent {
  private readonly destroyRef = inject(DestroyRef);
}