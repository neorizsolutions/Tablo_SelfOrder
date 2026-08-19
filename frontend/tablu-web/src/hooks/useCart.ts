// Cart state managed purely in-memory (localStorage for persistence across refresh)
import { useState, useEffect } from 'react';

export interface CartItem {
  id: string;
  name: string;
  price: number;
  quantity: number;
  image: string | null;
}

const CART_KEY = 'tablu_cart';
const QR_KEY = 'tablu_qr_token';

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
      localStorage.setItem(QR_KEY, qrToken);
      return [];
    }
    return loadCart();
  });

  useEffect(() => {
    saveCart(items);
  }, [items]);

  function addItem(item: Omit<CartItem, 'quantity'>) {
    setItems(prev => {
      const existing = prev.find(i => i.id === item.id);
      if (existing) {
        return prev.map(i => i.id === item.id ? { ...i, quantity: i.quantity + 1 } : i);
      }
      return [...prev, { ...item, quantity: 1 }];
    });
  }

  function removeItem(id: string) {
    setItems(prev => {
      const existing = prev.find(i => i.id === id);
      if (existing && existing.quantity > 1) {
        return prev.map(i => i.id === id ? { ...i, quantity: i.quantity - 1 } : i);
      }
      return prev.filter(i => i.id !== id);
    });
  }

  function clearCart() {
    setItems([]);
    localStorage.removeItem(CART_KEY);
  }

  const subtotal = items.reduce((sum, i) => sum + i.price * i.quantity, 0);
  const totalItems = items.reduce((sum, i) => sum + i.quantity, 0);

  return { items, addItem, removeItem, clearCart, subtotal, totalItems };
}
