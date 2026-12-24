import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DialogFrameComponent } from './dialog-frame.component';
import { letDialogsOpenInTests } from './dialogs-that-open-in-tests';

@Component({
  imports: [DialogFrameComponent],
  template: `<ss-dialog-frame heading="Write value"><button type="button" disabled>Kind</button><input aria-label="Value" /></ss-dialog-frame>`,
})
class DialogWithAFieldComponent {}

@Component({
  imports: [DialogFrameComponent],
  template: `<ss-dialog-frame heading="Value" [isOnlyToRead]="true"><button type="button">Full screen</button></ss-dialog-frame>`,
})
class DialogOnlyToReadComponent {}

describe('the frame of a dialog', () => {
  beforeEach(letDialogsOpenInTests);

  it('starts from its first field rather than from the button that closes it', async () => {
    const fixture = TestBed.createComponent(DialogWithAFieldComponent);
    document.body.append(fixture.nativeElement);
    await fixture.whenStable();

    expect(document.activeElement?.getAttribute('aria-label')).toBe('Value');
  });

  it('starts from the button that closes it when there is only something to read', async () => {
    const fixture = TestBed.createComponent(DialogOnlyToReadComponent);
    document.body.append(fixture.nativeElement);
    await fixture.whenStable();

    expect(document.activeElement?.textContent?.trim()).toBe('Close');
  });
});
