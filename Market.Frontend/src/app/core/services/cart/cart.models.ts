/**
 * Stavka korpe (čuva se u localStorage).
 *
 * name/price/imageUrl/variantLabel su kopija u trenutku dodavanja – samo za prikaz. Narudžba šalje
 * proizvod, varijantu i količinu, a cijenu računa server po trenutnoj cijeni.
 */
export interface CartItem {
  productId: number;
  /** odabrana varijanta (veličina, boja, dimenzija) ili null za proizvod bez varijanti */
  variantId: number | null;
  /** npr. "M / crna" – samo za prikaz */
  variantLabel: string | null;
  name: string;
  /** cijena u KM u trenutku dodavanja (cijena varijante, ako je odabrana) */
  price: number;
  quantity: number;
  imageUrl: string | null;
}

/** Ono što je potrebno da se proizvod doda u korpu (odgovara DTO-ima proizvoda). */
export interface CartProduct {
  id: number;
  name: string;
  price: number;
  imageUrl?: string | null;
}

/** Odabrana varijanta pri dodavanju u korpu. */
export interface CartVariant {
  id: number;
  label: string;
  price: number;
}

/** Ista stavka = isti proizvod I ista varijanta (M i L iste majice su dvije stavke). */
export function cartItemKey(item: { productId: number; variantId: number | null }): string {
  return `${item.productId}-${item.variantId ?? 0}`;
}

export const CART_MAX_QUANTITY = 999;
