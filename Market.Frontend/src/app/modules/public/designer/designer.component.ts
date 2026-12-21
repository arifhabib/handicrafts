import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { ProductsApiService } from '../../../api-services/products/products-api.service';
import { GetProductByIdQueryDto } from '../../../api-services/products/products-api.models';
import { ProductVariantsApiService } from '../../../api-services/product-variants/product-variants-api.service';
import { GetProductVariantByIdQueryDto } from '../../../api-services/product-variants/product-variants-api.model';
import { PersonalizationTypesApiService } from '../../../api-services/personalization-types/personalization-types-api.service';
import { GetPersonalizationTypeByIdQueryDto } from '../../../api-services/personalization-types/personalization-types-api.model';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';

/**
 * Dizajner personalizovanog proizvoda (/personalize/:id?variantId=..&quantity=..).
 *
 * Korak 1 – proizvod i opcije (izabrane na stranici proizvoda, ovdje se potvrđuju).
 * Koraci 2 i 3 – dizajn (tekst, slika ili gotov motiv) i pregled sa cijenom – dolaze u #10.
 */
@Component({
  selector: 'app-designer',
  standalone: false,
  templateUrl: './designer.component.html',
  styleUrl: './designer.component.scss'
})
export class DesignerComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private productsApi = inject(ProductsApiService);
  private variantsApi = inject(ProductVariantsApiService);
  private typesApi = inject(PersonalizationTypesApiService);
  private destroyRef = inject(DestroyRef);

  product?: GetProductByIdQueryDto;
  variant: GetProductVariantByIdQueryDto | null = null;
  personalizationType?: GetPersonalizationTypeByIdQueryDto;
  quantity = 1;

  isLoading = true;
  errorMessage: string | null = null;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    const params = this.route.snapshot.queryParamMap;
    const variantId = Number(params.get('variantId')) || null;
    this.quantity = Math.max(1, Math.trunc(Number(params.get('quantity')) || 1));

    this.productsApi
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (product) => {
          if (!product.personalizationTypeId) {
            this.fail('DESIGNER.NOT_PERSONALIZABLE');
            return;
          }
          this.product = product;

          // vrsta personalizacije i (ako je izabrana) varijanta, paralelno
          forkJoin({
            type: this.typesApi.getById(product.personalizationTypeId),
            variant: variantId ? this.variantsApi.getById(variantId) : of(null)
          })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
              next: ({ type, variant }) => {
                // varijanta iz adrese mora pripadati ovom proizvodu
                this.variant = variant && variant.productId === product.id ? variant : null;
                this.personalizationType = type;
                this.isLoading = false;
              },
              error: (err) => this.fail(getErrorMessage(err))
            });
        },
        error: (err) => this.fail(getErrorMessage(err))
      });
  }

  get variantLabel(): string | null {
    if (!this.variant) {
      return null;
    }
    return [this.variant.size, this.variant.color, this.variant.dimension].filter((x) => !!x).join(' / ');
  }

  /** cijena jednog komada: varijante, ako je izabrana, inače proizvoda */
  get unitPrice(): number {
    return this.variant?.price ?? this.product?.price ?? 0;
  }

  private fail(message: string): void {
    this.errorMessage = message;
    this.isLoading = false;
  }
}
