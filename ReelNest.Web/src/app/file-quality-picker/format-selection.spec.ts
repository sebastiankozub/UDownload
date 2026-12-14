import { FormatSelection } from './format-selection';

describe('FormatSelection', () => {
  it('cannot be queued and makes no request when nothing is selected', () => {
    const selection = new FormatSelection();

    expect(selection.canQueue).toBeFalse();
    expect(selection.request('abc')).toBeNull();
  });

  it('keeps one format of each kind: a new pick replaces the earlier one', () => {
    const selection = new FormatSelection();

    selection.pick('audio', '139');
    selection.pick('audio', '140');
    selection.pick('video', '137');

    expect(selection.isSelected('audio', '139')).toBeFalse();
    expect(selection.isSelected('audio', '140')).toBeTrue();
    expect(selection.isSelected('video', '137')).toBeTrue();
    expect(selection.canQueue).toBeTrue();
    expect(selection.request('abc')).toEqual({ videoId: 'abc', audioFormatIds: ['140'], videoFormatIds: ['137'] });
  });

  it('clears a format picked again', () => {
    const selection = new FormatSelection();

    selection.pick('audio', '140');
    selection.pick('audio', '140');

    expect(selection.isSelected('audio', '140')).toBeFalse();
    expect(selection.canQueue).toBeFalse();
    expect(selection.request('abc')).toBeNull();
  });
});
