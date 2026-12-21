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
  /** dizajn personalizovanog proizvoda ili null za običan proizvod */
  personalization: CartPersonalization | null;
}

/**
 * Dizajn personalizovanog komada: tekst, vlastita slika kupca i/ili gotov motiv.
 * name/price polja su kopija za prikaz; narudžba (#11) šalje vrstu, tekst, sliku i motiv,
 * a cijenu ponovo računa server.
 */
export interface CartPersonalization {
  /** jedinstven ID dizajna – svaki dizajn je posebna stavka korpe */
  designId: string;
  personalizationTypeId: number;
  typeName: string;
  /** cijena personalizacije po komadu (KM), već uračunata u price stavke */
  priceKm: number;
  productionDays: number;
  text: string | null;
  /** vlastita slika kupca (/uploads/personalizations/...) */
  imageUrl: string | null;
  designTemplateId: number | null;
  designTemplateName: string | null;
  designTemplateImageUrl: string | null;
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

/**
 * Ista stavka = isti proizvod I ista varijanta (M i L iste majice su dvije stavke).
 * Personalizovani komadi su uvijek posebne stavke (dvije šolje s različitim natpisom), pa ključ ima i ID dizajna.
 */
export function cartItemKey(item: {
  productId: number;
  variantId: number | null;
  personalization?: { designId: string } | null;
}): string {
  const base = `${item.productId}-${item.variantId ?? 0}`;
  return item.personalization ? `${base}-${item.personalization.designId}` : base;
}

export const CART_MAX_QUANTITY = 999;
