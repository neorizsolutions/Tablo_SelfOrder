import { AccessStatus, type PlatformRestaurantResponse } from '../../services/api';

export function getRestaurantReadiness(restaurant: PlatformRestaurantResponse) {
  const modules = restaurant.enabledModules ?? [];
  const hasMenu = modules.some(module => ['DigitalMenu', 'OnlineOrdering', 'CounterBilling'].includes(module));
  const usesQr = modules.includes('DigitalMenu') || modules.includes('OnlineOrdering');

  return [
    { label: 'Restaurant access', issue: 'Restaurant access is blocked or inactive', ready: restaurant.isActive && restaurant.accessStatus !== AccessStatus.Blocked },
    { label: 'Owner account active', issue: 'Owner account is inactive', ready: restaurant.ownerIsActive },
    { label: 'At least one feature enabled', issue: 'No restaurant features enabled', ready: modules.length > 0 },
    ...(hasMenu ? [{ label: 'Menu has items', issue: 'No menu items added', ready: restaurant.menuItemsCount > 0 }] : []),
    ...(usesQr ? [{ label: 'QR code generated', issue: 'QR code has not been generated', ready: restaurant.hasQrCode }] : []),
    ...(modules.includes('OnlineOrdering') ? [{ label: 'Payment configured', issue: 'Online payment setup is incomplete', ready: restaurant.hasPaymentConfigured }] : []),
  ];
}
