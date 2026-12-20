import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { filter, switchMap, tap } from 'rxjs';
import { ProductVariantsApiService } from '../../../../api-services/product-variants/product-variants-api.service';
import {
  ListProductVariantsQueryDto,
  ListProductVariantsRequest
} from '../../../../api-services/product-variants/product-variants-api.model';
import { ProductsApiService } from '../../../../api-services/products/products-api.service';
import { ListProductsQueryDto, ListProductsRequest } from '../../../../api-services/products/products-api.models';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { DialogHelperService } from '../../../shared/services/dialog-helper.service';
import { DialogButton } from '../../../shared/models/dialog-config.model';
import { MatDialog } from '@angular/material/dialog';
import { ProductVariantDialogData, ProductVariantUpsertComponent } from './product-variant-upsert/product-variant-upsert.component';
/**
 * Varijante proizvoda – lista (/admin/product-variants).
 * Filter po proizvodu i statusu, straničenje, brisanje uz potvrdu.
 */
@Component({
  selector: 'app-product-variants',
  standalone: false,
  templateUrl: './product-variants.component.html',
  styleUrl: './product-variants.component.scss'
})
export class ProductVariantsComponent
  extends BaseListPagedComponent<ListProductVariantsQueryDto, ListProductVariantsRequest>
  implements OnInit
{
  // servisi koje komponenta koristi (inject = Angular ih sam napravi i preda)
  private api = inject(ProductVariantsApiService);
  private productsApi = inject(ProductsApiService);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);
    private dialog = inject(MatDialog);

  // kolone tabele, ovim redom (imena se poklapaju sa matColumnDef u HTML-u)
  readonly displayedColumns = ['productName', 'size', 'color', 'dimension', 'price', 'stockQuantity', 'isEnabled', 'actions'];

  /** proizvodi za filter (dropdown) */
  products: ListProductsQueryDto[] = [];

  // kontrole filtera: null znači "svi"
  readonly productControl = new FormControl<number | null>(null);
  readonly enabledControl = new FormControl<boolean | null>(null);

  constructor() {
    super();
    this.request = new ListProductVariantsRequest();
  }

  ngOnInit(): void {
    this.loadProducts();
    this.initList(); // prvo učitavanje liste

    // kad se promijeni filter → upiši ga u request i kreni od prve stranice
    this.productControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((productId) => {
      this.request.productId = productId;
      this.goToFirstPage();
    });

    this.enabledControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((onlyEnabled) => {
      this.request.onlyEnabled = onlyEnabled;
      this.goToFirstPage();
    });
  }

  /** Poziva backend sa trenutnim filterima i stranicom. Paginator je zove sam kad se promijeni stranica. */
  protected loadPagedData(): void {
    this.startLoading();

    this.api
      .list(this.request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.handlePageResult(response); // upiše items, ukupan broj, stranicu
          this.stopLoading();
        },
        error: (err) => this.stopLoading(getErrorMessage(err))
      });
  }

  onDelete(variant: ListProductVariantsQueryDto): void {
    this.dialogHelper
      .confirmDelete(this.label(variant), 'PRODUCT_VARIANTS.DELETE_MESSAGE') // modal za potvrdu
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE), // nastavi samo ako je kliknuo "Obriši"
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(variant.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('PRODUCT_VARIANTS.DELETED'));
          this.loadPagedData(); // osvježi listu
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

    onCreate(): void {
    this.openDialog({ mode: 'create', products: this.products }, 'PRODUCT_VARIANTS.CREATED');
  }

  onEdit(variant: ListProductVariantsQueryDto): void {
    this.openDialog({ mode: 'edit', id: variant.id, products: this.products }, 'PRODUCT_VARIANTS.UPDATED');
  }

  /** Otvori dijalog; kad se zatvori sa true (snimljeno) → toast i osvježi listu. */
  private openDialog(data: ProductVariantDialogData, successKey: string): void {
    this.dialog
      .open(ProductVariantUpsertComponent, { width: '600px', maxWidth: '95vw', data })
      .afterClosed()
      .subscribe((saved: boolean) => {
        if (saved) {
          this.toaster.success(this.translate.instant(successKey));
          this.loadPagedData();
        }
      });
  }

  /** "M / crna" ili "20 x 30 cm" – opis varijante od polja koja nisu prazna */
  label(variant: ListProductVariantsQueryDto): string {
    return [variant.size, variant.color, variant.dimension].filter((x) => !!x).join(' / ');
  }

  /** Proizvodi za dropdown (admin vidi sve). */
  private loadProducts(): void {
    const request = new ListProductsRequest();
    request.paging.pageSize = 100;

    this.productsApi
      .list(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => (this.products = response.items),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }

  private goToFirstPage(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }
}