import { Component, computed, input, signal } from '@angular/core';

@Component({
  selector: 'app-collapsible-text',
  templateUrl: './collapsible-text.component.html',
  styleUrl: './collapsible-text.component.scss',
})
export class CollapsibleTextComponent {
  readonly text = input<string | null>(null);
  readonly limit = input(300);

  readonly expanded = signal(false);
  readonly isLong = computed(() => (this.text()?.length ?? 0) > this.limit());

  toggle(): void {
    this.expanded.update(v => !v);
  }
}
