import { computed, Injectable, signal } from '@angular/core';
import {
  CART_MAX_QUANTITY,
  CartItem,
  CartPersonalization,
  CartProduct,
  CartVariant,
  cartItemKey
} from './cart.models';

/**
 * Korpa kupca: stanje u signalu, kopija u localStorage (ostaje nakon refresha).
 *
 * Komponente čitaju signale (items(), itemCount(), total()) i mijenjaju korpu samo kroz
 * metode ovog servisa. Stanje se nikad ne mijenja "u mjestu" – uvijek se postavlja novi niz,
 * pa signal javi promjenu svima koji ga čitaju (badge u headeru, stranica korpe, checkout).
 */
@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly STORAGE_KEY = 'market_cart_v1';

  private readonly _items = signal<CartItem[]>(this.readStorage());

  /** stavke korpe (readonly) */
  readonly items = this._items.asReadonly();

  /** broj različitih proizvoda (badge u headeru) */
  readonly itemCount = computed(() => this._items().length);

  /** ukupna količina svih stavki */
  readonly totalQuantity = computed(() =>
    this._items().reduce((sum, item) => sum + item.quantity, 0)
  );

  /** ukupno u KM po cijenama iz korpe (informativno – konačni iznos računa server) */
  readonly total = computed(() =>
    this._items().reduce((sum, item) => sum + item.price * item.quantity, 0)
  );

  readonly isEmpty = computed(() => this._items().length === 0);

  /** ima li u korpi personalizovanih stavki */
  readonly hasPersonalized = computed(() => this._items().some((i) => !!i.personalization));

  /**
   * Dodaje proizvod (i odabranu varijantu); ako je ista stavka već u korpi, povećava količinu.
   * Cijena stavke je cijena varijante, ako je odabrana.
   */
  add(product: CartProduct, quantity = 1, variant: CartVariant | null = null): void {
    const key = cartItemKey({ productId: product.id, variantId: variant?.id ?? null });
    const existing = this._items().find((i) => cartItemKey(i) === key);

    if (existing) {
      this.setQuantity(key, existing.quantity + quantity);
      return;
    }

    this.update([
      ...this._items(),
      {
        productId: product.id,
        variantId: variant?.id ?? null,
        variantLabel: variant?.label ?? null,
        name: product.name,
        price: variant?.price ?? product.price,
        quantity: clampQuantity(quantity),
        imageUrl: product.imageUrl ?? null,
        personalization: null
      }
    ]);
  }

  /**
   * Dodaje personalizovani komad iz dizajnera – uvijek kao novu stavku (svaki dizajn je poseban).
   * Cijena = cijena proizvoda/varijante + cijena personalizacije.
   */
  addPersonalized(
    product: CartProduct,
    quantity: number,
    variant: CartVariant | null,
    personalization: CartPersonalization
  ): void {
    this.update([
      ...this._items(),
      {
        productId: product.id,
        variantId: variant?.id ?? null,
        variantLabel: variant?.label ?? null,
        name: product.name,
        price: (variant?.price ?? product.price) + personalization.priceKm,
        quantity: clampQuantity(quantity),
        imageUrl: product.imageUrl ?? null,
        personalization
      }
    ]);
  }

  /** Postavlja tačnu količinu (1..999) stavke sa tim ključem (vidi cartItemKey). */
  setQuantity(key: string, quantity: number): void {
    this.update(
      this._items().map((item) =>
        cartItemKey(item) === key ? { ...item, quantity: clampQuantity(quantity) } : item
      )
    );
  }

  remove(key: string): void {
    this.update(this._items().filter((item) => cartItemKey(item) !== key));
  }

  clear(): void {
    this.update([]);
  }

  private update(items: CartItem[]): void {
    this._items.set(items);
    try {
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(items));
    } catch {
      // localStorage nije dostupan ili je pun → korpa radi do refresha stranice
    }
  }

  /**
   * localStorage može sadržavati bilo šta (stara verzija aplikacije, ručna izmjena),
   * pa zadržavamo samo ispravne stavke.
   */
  private readStorage(): CartItem[] {
    try {
      const parsed: unknown = JSON.parse(localStorage.getItem(this.STORAGE_KEY) ?? '[]');
      if (!Array.isArray(parsed)) {
        return [];
      }
      return parsed
        .filter(
          (i): i is CartItem =>
            !!i &&
            Number.isInteger(i.productId) &&
            typeof i.name === 'string' &&
            typeof i.price === 'number' &&
            Number.isInteger(i.quantity) &&
            // stavka s pokvarenim dizajnom se odbacuje (ne smije postati običan proizvod)
            (i.personalization == null || isValidPersonalization(i.personalization))
        )
        .map((i) => ({
          ...i,
          // stavke snimljene prije varijanti nemaju ova polja
          variantId: Number.isInteger(i.variantId) ? i.variantId : null,
          variantLabel: typeof i.variantLabel === 'string' ? i.variantLabel : null,
          quantity: clampQuantity(i.quantity),
          imageUrl: i.imageUrl ?? null,
          personalization: i.personalization ?? null
        }));
    } catch {
      return [];
    }
  }
}

function isValidPersonalization(p: unknown): p is CartPersonalization {
  const x = p as CartPersonalization;
  return (
    !!x &&
    typeof x.designId === 'string' &&
    Number.isInteger(x.personalizationTypeId) &&
    typeof x.typeName === 'string' &&
    typeof x.priceKm === 'number'
  );
}

function clampQuantity(quantity: number): number {
  const whole = Math.trunc(Number(quantity));
  return Number.isFinite(whole) ? Math.min(Math.max(whole, 1), CART_MAX_QUANTITY) : 1;
}
