import { Directive, ElementRef, afterRenderEffect, inject, input } from '@angular/core';
import { TreeStore } from './tree-store';

@Directive({ selector: '[ssScrolledToWhenRevealed]' })
export class ScrolledToWhenRevealedDirective {
  private readonly tree = inject(TreeStore);
  private readonly row = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly namespacePath = input.required<string>({ alias: 'ssScrolledToWhenRevealed' });

  constructor() {
    afterRenderEffect(() => {
      if (this.tree.revealed() !== this.namespacePath()) return;
      this.row.nativeElement.scrollIntoView({ block: 'center' });
      this.tree.revealed.set(undefined);
    });
  }
}
