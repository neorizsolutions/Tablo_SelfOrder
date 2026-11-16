import { menuThemeStyle } from './menuTheme';
import React, { useState, useEffect, useRef } from 'react';
import { useParams, useSearchParams } from 'react-router-dom';
import { fetchPublicDigitalMenu } from '../../services/api';
import type { PublicDigitalMenuResponse, PublicDigitalMenuCategoryResponse, PublicDigitalMenuItemResponse } from '../../services/api';
import { Phone, MapPin, AlertCircle, Utensils, Eye } from 'lucide-react';
import './DigitalMenuPage.css';

export const DigitalMenuPage: React.FC = () => {
  const { qrToken } = useParams<{ qrToken: string }>();
  const [searchParams] = useSearchParams();
  const isPreview = searchParams.get('preview') === 'true';

  const [menu, setMenu] = useState<PublicDigitalMenuResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [activeCategory, setActiveCategory] = useState<string | null>(null);

  const categoryRefs = useRef<Record<string, HTMLElement | null>>({});

  useEffect(() => {
    if (!qrToken) {
      setError('Invalid QR code.');
      setLoading(false);
      return;
    }

    fetchPublicDigitalMenu(qrToken).then((res) => {
      if (res.succeeded && res.data) {
        setMenu(res.data);
        if (res.data.categories.length > 0) {
          setActiveCategory(res.data.categories[0].id);
        }
      } else {
        setError(res.message || 'Menu is currently unavailable or invalid QR code.');
      }
      setLoading(false);
    }).catch(() => {
      setError('Could not connect to service. Please try again.');
      setLoading(false);
    });
  }, [qrToken]);

  const scrollToCategory = (categoryId: string) => {
    setActiveCategory(categoryId);
    const element = categoryRefs.current[categoryId];
    if (element) {
      const yOffset = -80;
      const y = element.getBoundingClientRect().top + window.pageYOffset + yOffset;
      window.scrollTo({ top: y, behavior: 'smooth' });
    }
  };

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-slate-50 p-4">
        <div className="w-10 h-10 border-4 border-sky-600 border-t-transparent rounded-full animate-spin mb-4"></div>
        <p className="text-slate-600 font-medium text-sm">Loading digital menu...</p>
      </div>
    );
  }

  if (error || !menu) {
    return (
      <div className="min-h-screen bg-slate-50 flex flex-col items-center justify-center p-6 text-center">
        <div className="w-16 h-16 bg-rose-100 text-rose-600 rounded-full flex items-center justify-center mb-4">
          <AlertCircle className="w-8 h-8" />
        </div>
        <h2 className="text-xl font-bold text-slate-800 mb-2">Digital Menu Unavailable</h2>
        <p className="text-slate-600 text-sm max-w-sm mb-6">
          {error || 'The requested digital menu could not be loaded.'}
        </p>
        <p className="text-xs text-slate-400">Please speak with restaurant staff for assistance.</p>
      </div>
    );
  }

  const allCategories = menu.categories || [];
  const totalItems = allCategories.reduce((acc: number, cat: PublicDigitalMenuCategoryResponse) => acc + cat.items.length, 0);

  return (
    <div className="digital-menu-container" style={menuThemeStyle(menu.theme)}>
      {isPreview && (
        <div className="bg-amber-500 text-white text-xs font-semibold py-2 px-4 flex items-center justify-center gap-2 sticky top-0 z-50 shadow-sm">
          <Eye className="w-4 h-4" />
          <span>Preview Mode: This is how customers experience your contactless digital menu</span>
        </div>
      )}

      {/* Restaurant Branding Header */}
      <header className="digital-menu-header">
        {menu.logoUrl ? (
          <img src={menu.logoUrl} alt={menu.restaurantName} className="digital-menu-logo" />
        ) : (
          <div className="digital-menu-logo-placeholder">
            {menu.restaurantName.charAt(0).toUpperCase()}
          </div>
        )}
        <h1 className="text-2xl font-bold tracking-tight mb-2">{menu.restaurantName}</h1>

        <div className="flex flex-wrap items-center justify-center gap-4 text-xs">
          {menu.phone && (
            <div className="flex items-center gap-1">
              <Phone className="w-3.5 h-3.5" />
              <span>{menu.phone}</span>
            </div>
          )}
          {menu.address && (
            <div className="flex items-center gap-1">
              <MapPin className="w-3.5 h-3.5" />
              <span>{menu.address}</span>
            </div>
          )}
        </div>
      </header>

      {/* Category Pills Navigation */}
      {allCategories.length > 0 && (
        <nav className="digital-menu-nav">
          {allCategories.map((cat: PublicDigitalMenuCategoryResponse) => (
            <button
              key={cat.id}
              onClick={() => scrollToCategory(cat.id)}
              className={`digital-menu-pill ${activeCategory === cat.id ? 'active' : ''}`}
            >
              {cat.name} ({cat.items.length})
            </button>
          ))}
        </nav>
      )}

      {/* Menu Categories and Items Content */}
      <main className="digital-menu-content">
        {totalItems === 0 ? (
          <div className="bg-white rounded-2xl p-8 text-center border border-slate-200 mt-6 shadow-sm">
            <Utensils className="w-12 h-12 text-slate-300 mx-auto mb-3" />
            <h3 className="text-lg font-bold text-slate-700 mb-1">Menu Being Prepared</h3>
            <p className="text-slate-500 text-sm max-w-xs mx-auto">
              Our culinary team is currently updating this menu. Please check back shortly!
            </p>
          </div>
        ) : (
          allCategories.map((cat: PublicDigitalMenuCategoryResponse) => (
            <section
              key={cat.id}
              ref={(el) => { categoryRefs.current[cat.id] = el; }}
              className="digital-category-section"
            >
              <div className="digital-category-title">
                <span>{cat.name}</span>
                <span className="text-xs font-normal text-slate-400">({cat.items.length})</span>
              </div>
              {cat.description && (
                <p className="digital-category-desc">{cat.description}</p>
              )}

              <div>
                {cat.items.map((item: PublicDigitalMenuItemResponse) => (
                  <article
                    key={item.id}
                    className={`digital-item-card ${!item.isAvailable ? 'unavailable' : ''}`}
                  >
                    <div className="digital-item-details">
                      <div className="flex items-center">
                        <h4 className="digital-item-name">{item.name}</h4>
                        {!item.isAvailable && (
                          <span className="digital-badge-unavailable">Sold Out</span>
                        )}
                      </div>
                      {item.description && (
                        <p className="digital-item-desc">{item.description}</p>
                      )}
                      <div className="digital-item-price">
                        {menu.currency} {item.price.toFixed(2)}
                      </div>
                    </div>

                    {item.imageUrl && (
                      <img
                        src={item.imageUrl}
                        alt={item.name}
                        className="digital-item-img"
                        loading="lazy"
                      />
                    )}
                  </article>
                ))}
              </div>
            </section>
          ))
        )}
      </main>
    </div>
  );
};

export default DigitalMenuPage;
