import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { forkJoin } from 'rxjs';
import { ProductsApiService } from '../../../api-services/products/products-api.service';
import { GetProductByIdQueryDto } from '../../../api-services/products/products-api.models';
import { ProductVariantsApiService } from '../../../api-services/product-variants/product-variants-api.service';
import {
  ListProductVariantsQueryDto,
  ListProductVariantsRequest
} from '../../../api-services/product-variants/product-variants-api.model';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { CartService } from '../../../core/services/cart/cart.service';
import { CART_MAX_QUANTITY } from '../../../core/services/cart/cart.models';
import { ToasterService } from '../../../core/services/toaster.service';

/** Obilježja po kojima se bira varijanta. */
type Attribute = 'size' | 'color' | 'dimension';

/**
 * Stranica proizvoda (/product/:id): slika, opis, izbor varijante (veličina, boja, dimenzija),
 * cijena i zaliha odabrane varijante, dodavanje u korpu.
 *
 * Izbor radi ovako: za svako obilježje koje varijante imaju kupac bira jednu vrijednost.
 * Varijanta je odabrana kad postoji tačno ona koja se slaže u SVIM obilježjima.
 * Vrijednost koja ne postoji uz već odabrane (npr. XL u bijeloj) je onemogućena.
 */
@Component({
  selector: 'app-product-details',
  standalone: false,
  templateUrl: './product-details.component.html',
  styleUrl: './product-details.component.scss'
})
export class ProductDetailsComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private productsApi = inject(ProductsApiService);
  private variantsApi = inject(ProductVariantsApiService);
  private cart = inject(CartService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  product?: GetProductByIdQueryDto;
  variants: ListProductVariantsQueryDto[] = [];
  isLoading = true;
  errorMessage: string | null = null;

  /** obilježja koja varijante ovog proizvoda imaju, sa mogućim vrijednostima */
  attributes: { key: Attribute; labelKey: string; values: string[] }[] = [];
  /** odabrana vrijednost po obilježju */
  selected: Record<Attribute, string | null> = { size: null, color: null, dimension: null };
  quantity = 1;

  ngOnInit(): void {
    // ista komponenta ostaje kad se ide sa jednog proizvoda na drugi → slušamo promjenu :id
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.load(Number(params.get('id')));
    });
  }

  private load(id: number): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.selected = { size: null, color: null, dimension: null };
    this.quantity = 1;

    const variantsRequest = new ListProductVariantsRequest();
    variantsRequest.productId = id;
    variantsRequest.onlyEnabled = true;
    variantsRequest.paging.pageSize = 100;

    // proizvod i varijante paralelno; forkJoin čeka oba odgovora
    forkJoin({
      product: this.productsApi.getById(id),
      variants: this.variantsApi.list(variantsRequest)
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ product, variants }) => {
          this.product = product;
          this.variants = variants.items;
          this.attributes = this.buildAttributes();
          // samo jedna mogućnost u obilježju → odmah odabrana
          for (const attribute of this.attributes) {
            if (attribute.values.length === 1) {
              this.selected[attribute.key] = attribute.values[0];
            }
          }
          this.isLoading = false;
        },
        error: (err) => {
          this.errorMessage = getErrorMessage(err);
          this.isLoading = false;
        }
      });
  }

  get hasVariants(): boolean {
    return this.variants.length > 0;
  }

  /** Varijanta koja se slaže u svim obilježjima, ili null dok izbor nije potpun. */
  get selectedVariant(): ListProductVariantsQueryDto | null {
    if (!this.hasVariants || this.attributes.some((a) => this.selected[a.key] === null)) {
      return null;
    }
    return this.variants.find((v) => this.matches(v, this.selected)) ?? null;
  }

  /** Cijena za prikaz: odabrane varijante, ili najniža ("od …") dok varijanta nije odabrana. */
  get price(): number {
    if (!this.hasVariants) {
      return this.product?.price ?? 0;
    }
    return this.selectedVariant?.price ?? Math.min(...this.variants.map((v) => v.price));
  }

  get showsFromPrice(): boolean {
    return this.hasVariants && !this.selectedVariant && new Set(this.variants.map((v) => v.price)).size > 1;
  }

  /** Zaliha odabrane varijante ili proizvoda; null dok varijanta nije odabrana. */
  get stock(): number | null {
    if (!this.hasVariants) {
      return this.product?.stockQuantity ?? 0;
    }
    return this.selectedVariant?.stockQuantity ?? null;
  }

  get canAddToCart(): boolean {
    const stock = this.stock;
    return stock !== null && stock > 0 && this.quantity >= 1 && this.quantity <= stock;
  }

  get maxQuantity(): number {
    return Math.min(this.stock ?? 1, CART_MAX_QUANTITY);
  }

  /** Može li se ova vrijednost odabrati uz ono što je već odabrano u DRUGIM obilježjima? */
  isAvailable(key: Attribute, value: string): boolean {
    const wanted = { ...this.selected, [key]: value };
    return this.variants.some((v) => this.matches(v, wanted, true));
  }

  select(key: Attribute, value: string): void {
    // ponovni klik na istu vrijednost poništava izbor
    this.selected = { ...this.selected, [key]: this.selected[key] === value ? null : value };
    this.quantity = 1;
  }

  setQuantity(value: number): void {
    this.quantity = Number.isFinite(value) ? Math.min(Math.max(Math.trunc(value), 1), this.maxQuantity) : 1;
  }

  addToCart(): void {
    if (!this.product || !this.canAddToCart) {
      return;
    }

    const variant = this.selectedVariant;
    this.cart.add(
      this.product,
      this.quantity,
      variant ? { id: variant.id, label: this.label(variant), price: variant.price } : null
    );
    this.toaster.success(this.translate.instant('CART.ADDED', { name: this.product.name }), 2000);
  }

  /** personalizovani proizvod: ne ide direktno u korpu, nego kroz dizajner */
  get isPersonalizable(): boolean {
    return !!this.product?.personalizationTypeId;
  }

  /** U dizajner sa odabranom varijantom i količinom (u adresi, da refresh ne izgubi izbor). */
  personalize(): void {
    if (!this.product || !this.canAddToCart) {
      return;
    }
    this.router.navigate(['/personalize', this.product.id], {
      queryParams: { variantId: this.selectedVariant?.id ?? null, quantity: this.quantity }
    });
  }

  /** "M / crna" ili "20 x 30 cm" */
  label(variant: ListProductVariantsQueryDto): string {
    return [variant.size, variant.color, variant.dimension].filter((x) => !!x).join(' / ');
  }

  /**
   * Slaže li se varijanta sa izborom. Kad je partial true, neodabrana obilježja se ne gledaju
   * (za provjeru dostupnosti); inače moraju biti ista i prazna obilježja.
   */
  private matches(variant: ListProductVariantsQueryDto, wanted: Record<Attribute, string | null>, partial = false): boolean {
    return (['size', 'color', 'dimension'] as Attribute[]).every((key) =>
      partial && wanted[key] === null ? true : (variant[key] ?? null) === wanted[key]
    );
  }

  private buildAttributes(): { key: Attribute; labelKey: string; values: string[] }[] {
    const definitions: { key: Attribute; labelKey: string }[] = [
      { key: 'size', labelKey: 'PRODUCT_DETAILS.SIZE' },
      { key: 'color', labelKey: 'PRODUCT_DETAILS.COLOR' },
      { key: 'dimension', labelKey: 'PRODUCT_DETAILS.DIMENSION' }
    ];
    return definitions
      .map((d) => ({
        ...d,
        // redoslijed kao u listi (backend sortira po cijeni), bez ponavljanja
        values: [...new Set(this.variants.map((v) => v[d.key]).filter((x): x is string => !!x))]
      }))
      .filter((d) => d.values.length > 0);
  }
}
