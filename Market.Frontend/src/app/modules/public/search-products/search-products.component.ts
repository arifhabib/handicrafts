import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { debounceTime, distinctUntilChanged, map, Subscription } from 'rxjs';
import { ProductsApiService } from '../../../api-services/products/products-api.service';
import {
  ListProductsQueryDto,
  ListProductsRequest
} from '../../../api-services/products/products-api.models';
import { ProductCategoriesApiService } from '../../../api-services/product-categories/product-categories-api.service';
import { ListProductCategoriesQueryDto } from '../../../api-services/product-categories/product-categories-api.model';
import { ProductVariantsApiService } from '../../../api-services/product-variants/product-variants-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { allItemsPaging } from '../../../core/models/paging/paging-utils';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * Javna pretraga proizvoda (/search, anonimno).
 *
 * Filteri su u adresi: /search?search=majica&categoryId=2&size=M&color=crna&inStock=true. Adresa je izvor istine –
 * link sa početne stranice, refresh i back/forward daju isti rezultat. Polja forme samo
 * mijenjaju adresu, a promjena adrese učitava podatke.
 */
@Component({
  selector: 'app-search-products',
  standalone: false,
  templateUrl: './search-products.component.html',
  styleUrl: './search-products.component.scss',
})
export class SearchProductsComponent
  extends BaseListPagedComponent<ListProductsQueryDto, ListProductsRequest>
  implements OnInit
{
  private productsApi = inject(ProductsApiService);
  private categoriesApi = inject(ProductCategoriesApiService);
  private variantsApi = inject(ProductVariantsApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly categoryControl = new FormControl<number | null>(null);
  readonly sizeControl = new FormControl<string | null>(null);
  readonly colorControl = new FormControl<string | null>(null);
  readonly inStockControl = new FormControl(false, { nonNullable: true });

  categories: ListProductCategoriesQueryDto[] = [];
  /** veličine i boje koje postoje kod aktivnih varijanti (za filtere) */
  sizes: string[] = [];
  colors: string[] = [];

  /** zahtjev koji je u toku – novi zahtjev ga otkazuje (stariji odgovor ne smije pregaziti noviji) */
  private loadSubscription?: Subscription;

  constructor() {
    super();
    this.request = new ListProductsRequest();
  }

  ngOnInit(): void {
    this.loadCategories();
    this.loadVariantOptions();

    // 1) adresa → filteri → učitavanje
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const search = params.get('search') ?? '';
        const categoryId = toPositiveInt(params.get('categoryId'));
        const size = params.get('size') || null;
        const color = params.get('color') || null;
        const inStock = params.get('inStock') === 'true';

        // emitEvent: false → ne pokreće valueChanges ispod (nema petlje adresa ↔ forma)
        this.searchControl.setValue(search, { emitEvent: false });
        this.categoryControl.setValue(categoryId, { emitEvent: false });
        this.sizeControl.setValue(size, { emitEvent: false });
        this.colorControl.setValue(color, { emitEvent: false });
        this.inStockControl.setValue(inStock, { emitEvent: false });

        this.request.search = search || null;
        this.request.categoryId = categoryId;
        this.request.size = size;
        this.request.color = color;
        this.request.inStockOnly = inStock || null;
        this.request.paging.page = 1;
        this.loadPagedData();
      });

    // 2) kucanje u pretrazi → adresa (tek kad korisnik zastane 400 ms)
    this.searchControl.valueChanges
      .pipe(
        map((value) => value.trim()),
        debounceTime(400),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((search) => this.updateUrl({ search: search || null }));

    // 3) izbor kategorije → adresa
    this.categoryControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((categoryId) => this.updateUrl({ categoryId }));

    // 4) veličina, boja, samo na stanju → adresa
    this.sizeControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((size) => this.updateUrl({ size }));
    this.colorControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((color) => this.updateUrl({ color }));
    this.inStockControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((inStock) => this.updateUrl({ inStock: inStock || null }));
  }

  get hasFilters(): boolean {
    return !!(this.request.search || this.request.categoryId || this.request.size || this.request.color || this.request.inStockOnly);
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.loadSubscription?.unsubscribe();
    this.loadSubscription = this.productsApi
      .list(this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response);
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }

  clearFilters(): void {
    this.updateUrl({ search: null, categoryId: null, size: null, color: null, inStock: null });
  }

  private loadCategories(): void {
    // dropdown treba SVE kategorije → allItemsPaging
    this.categoriesApi
      .list({ onlyEnabled: true, paging: allItemsPaging })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => (this.categories = response.items),
        // bez kategorija pretraga i dalje radi – filter samo ostaje prazan
        error: (err) => console.error('Load categories error:', err)
      });
  }

  private loadVariantOptions(): void {
    this.variantsApi
      .options()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => {
          this.sizes = options.sizes;
          this.colors = options.colors;
        },
        // bez opcija pretraga i dalje radi – filteri samo ostaju prazni
        error: (err) => console.error('Load variant options error:', err)
      });
  }

  /** null u queryParams uklanja parametar iz adrese. replaceUrl: kucanje ne puni historiju. */
  private updateUrl(queryParams: Params): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams,
      queryParamsHandling: 'merge',
      replaceUrl: true
    });
  }
}

function toPositiveInt(value: string | null): number | null {
  const n = Number(value);
  return value && Number.isInteger(n) && n > 0 ? n : null;
}
