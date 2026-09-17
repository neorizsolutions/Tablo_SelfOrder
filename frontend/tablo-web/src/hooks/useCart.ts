// Cart state managed purely in-memory (localStorage for persistence across refresh)
import { useState, useEffect } from 'react';

export interface CartItem {
  cartItemId: string; // Unique identifier for cart item grouping (id + modifiers)
  id: string;         // menuItemId
  name: string;
  price: number;      // base price + modifiers price
  basePrice: number;
  quantity: number;
  image: string | null;
  selectedModifiers: { id: string; name: string; price: number }[];
}

const CART_KEY = 'tablo_cart';
const QR_KEY = 'tablo_qr_token';
const IDEMPOTENCY_KEY = 'tablo_cart_idempotency';

function loadCart(): CartItem[] {
  try {
    return JSON.parse(localStorage.getItem(CART_KEY) ?? '[]');
  } catch {
    return [];
  }
}

function saveCart(items: CartItem[]) {
  localStorage.setItem(CART_KEY, JSON.stringify(items));
}

export function useCart(qrToken?: string) {
  const [items, setItems] = useState<CartItem[]>(() => {
    // Only restore cart if it belongs to the same QR session
    const savedQr = localStorage.getItem(QR_KEY);
    if (qrToken && savedQr !== qrToken) {
      localStorage.removeItem(CART_KEY);
      localStorage.removeItem(IDEMPOTENCY_KEY);
      localStorage.setItem(QR_KEY, qrToken);
      return [];
    }
    return loadCart();
  });

  const [idempotencyToken, setIdempotencyToken] = useState<string>(() => {
    const saved = localStorage.getItem(IDEMPOTENCY_KEY);
    if (saved) return saved;
    const newToken = crypto.randomUUID();
    localStorage.setItem(IDEMPOTENCY_KEY, newToken);
    return newToken;
  });

  const refreshIdempotencyToken = () => {
    const newToken = crypto.randomUUID();
    setIdempotencyToken(newToken);
    localStorage.setItem(IDEMPOTENCY_KEY, newToken);
    return newToken;
  };

  useEffect(() => {
    saveCart(items);
  }, [items]);

  function addItem(item: Omit<CartItem, 'quantity' | 'cartItemId' | 'price'>) {
    setItems(prev => {
      // Calculate derived fields
      const sortedModIds = [...item.selectedModifiers].map(m => m.id).sort().join(',');
      const cartItemId = `${item.id}|${sortedModIds}`;
      const modifiersTotal = item.selectedModifiers.reduce((sum, m) => sum + m.price, 0);
      const price = item.basePrice + modifiersTotal;

      const existing = prev.find(i => i.cartItemId === cartItemId);
      if (existing) {
        return prev.map(i => i.cartItemId === cartItemId ? { ...i, quantity: i.quantity + 1 } : i);
      }
      return [...prev, { ...item, cartItemId, price, quantity: 1 }];
    });
    refreshIdempotencyToken();
  }

  function removeItem(cartItemId: string) {
    setItems(prev => {
      const existing = prev.find(i => i.cartItemId === cartItemId);
      if (existing && existing.quantity > 1) {
        return prev.map(i => i.cartItemId === cartItemId ? { ...i, quantity: i.quantity - 1 } : i);
      }
      return prev.filter(i => i.cartItemId !== cartItemId);
    });
    refreshIdempotencyToken();
  }

  function clearCart() {
    setItems([]);
    localStorage.removeItem(CART_KEY);
    refreshIdempotencyToken();
  }

  const subtotal = items.reduce((sum, i) => sum + i.price * i.quantity, 0);
  const totalItems = items.reduce((sum, i) => sum + i.quantity, 0);

  return { items, addItem, removeItem, clearCart, subtotal, totalItems, idempotencyToken, refreshIdempotencyToken };
}
