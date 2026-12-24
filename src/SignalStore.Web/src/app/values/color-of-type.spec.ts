import { TestBed } from '@angular/core/testing';
import { FunctionRowComponent } from '../functions/function-row.component';
import { colorOfType } from './color-of-type';

describe('the colors of the types', () => {
  it('are the same in the choices and in the rows', async () => {
    const fixture = TestBed.createComponent(FunctionRowComponent);
    fixture.componentRef.setInput('function', { name: 'twice', definition: { kind: 'scalar', parameters: [], returnType: { kind: 'float' }, body: 'return 2;' } });
    await fixture.whenStable();

    const colored = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('.cell[style]');

    expect(colored?.textContent).toBe('Float');
    expect(colored?.style.color).toBe(colorOfType.float);
  });
});
