import { asUtc, withUtc } from './utc';

describe('asUtc', () => {
  it('marks zone-less timestamps as UTC', () => {
    expect(asUtc('2026-12-02T16:46:48.627166')).toBe('2026-12-02T16:46:48.627166Z');
    expect(asUtc('2026-12-02T16:46')).toBe('2026-12-02T16:46Z');
  });

  it('leaves timestamps with a zone and empty values alone', () => {
    expect(asUtc('2026-12-02T16:46:48.6Z')).toBe('2026-12-02T16:46:48.6Z');
    expect(asUtc('2026-12-02T16:46:48+02:00')).toBe('2026-12-02T16:46:48+02:00');
    expect(asUtc(null)).toBeNull();
  });

  it('fixes only the named fields', () => {
    expect(withUtc({ a: '2026-01-01T00:00:00', b: '2026-01-01T00:00:00' }, ['a'])).toEqual({
      a: '2026-01-01T00:00:00Z',
      b: '2026-01-01T00:00:00',
    });
  });
});
