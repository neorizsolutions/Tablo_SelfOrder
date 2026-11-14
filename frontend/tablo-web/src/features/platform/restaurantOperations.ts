import { useEffect, useState } from 'react';
import { fetchPlatformRestaurants, type PlatformRestaurantResponse } from '../../services/api';
import { getRestaurantReadiness } from './restaurantReadiness';

export function getRestaurantOperations(restaurant: PlatformRestaurantResponse) {
  const registered = new Date(restaurant.createdAtUtc);
  const month = registered.getUTCMonth();
  registered.setUTCFullYear(registered.getUTCFullYear() + 1);
  if (registered.getUTCMonth() !== month) registered.setUTCDate(0);
  const dueDate = (restaurant.subscriptionEndUtc ? new Date(restaurant.subscriptionEndUtc) : registered).toISOString().slice(0, 10);
  const today = new Date().toISOString().slice(0, 10);
  const days = (Date.parse(dueDate) - Date.parse(today)) / 86_400_000;
  const reasons = getRestaurantReadiness(restaurant).filter(check => !check.ready).map(check => check.issue);
  return { restaurant, dueDate, days, reasons };
}

export function useRestaurantOperations() {
  const [entries, setEntries] = useState<ReturnType<typeof getRestaurantOperations>[] | null>(null);
  const [error, setError] = useState(false);
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    let active = true;
    const load = async () => {
      const restaurants: PlatformRestaurantResponse[] = [];
      for (let page = 1; ; page++) {
        const result = await fetchPlatformRestaurants(page, 100);
        if (!active) return;
        if (!result.succeeded || !result.data) throw new Error('Restaurant list unavailable.');
        restaurants.push(...result.data.items);
        if (page >= result.data.totalPages || result.data.items.length === 0) break;
      }
      setEntries(restaurants.map(getRestaurantOperations).sort((a, b) => a.days - b.days));
      setError(false);
    };
    void load().catch(() => { if (active) setError(true); });
    return () => { active = false; };
  }, [revision]);

  return { entries, error, refresh: () => setRevision(value => value + 1) };
}
