import type { CSSProperties } from 'react';

export function menuThemeStyle(theme?: { primaryColor: string; accentColor: string }): CSSProperties {
  const valid = (color: string | undefined, fallback: string) => /^#[0-9a-f]{6}$/i.test(color ?? '') ? color! : fallback;
  const primary = valid(theme?.primaryColor, '#008a3b');
  const channels = [1, 3, 5].map(offset => {
    const value = parseInt(primary.slice(offset, offset + 2), 16) / 255;
    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  });
  const luminance = channels[0] * 0.2126 + channels[1] * 0.7152 + channels[2] * 0.0722;
  return {
    '--menu-primary': primary,
    '--menu-text-primary': luminance > 0.179 ? '#111827' : primary,
    '--menu-accent': valid(theme?.accentColor, '#006b2e'),
    '--menu-on-primary': luminance > 0.179 ? '#111827' : '#ffffff',
  } as CSSProperties;
}
