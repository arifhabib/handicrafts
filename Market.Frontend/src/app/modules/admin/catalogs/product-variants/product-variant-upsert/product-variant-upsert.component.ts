import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Observable } from 'rxjs';
import { ProductVariantsApiService } from '../../../../../api-services/product-variants/product-variants-api.service';
import { UpsertProductVariantCommand } from '../../../../../api-services/product-variants/product-variants-api.model';
import { ListProductsQueryDto } from '../../../../../api-services/products/products-api.models';
import { applyServerErrors } from '../../../../../core/forms/server-errors';
import { AppValidators } from '../../../../../core/forms/validators';
import { ToasterService } from '../../../../../core/services/toaster.service';

/** Šta lista šalje dijalogu kad ga otvori. */
export interface ProductVariantDialogData {
  mode: 'create' | 'edit';
  id?: number;
  products: ListProductsQueryDto[];
}

/** Tipovi polja forme. */
interface ProductVariantForm {
  productId: FormControl<number | null>;
  size: FormControl<string>;
  color: FormControl<string>;
  dimension: FormControl<string>;
  price: FormControl<number | null>;
  stockQuantity: FormControl<number | null>;
  isEnabled: FormControl<boolean>;
}

/** Isto pravilo kao validator na backendu: bar jedno od veličina / boja / dimenzija. */
const sizeColorOrDimension: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const size = group.get('size')?.value?.trim();
  const color = group.get('color')?.value?.trim();
  const dimension = group.get('dimension')?.value?.trim();
  return size || color || dimension ? null : { sizeColorOrDimension: true };
};

@Component({
  selector: 'app-product-variant-upsert',
  standalone: false,
  templateUrl: './product-variant-upsert.component.html',
  styleUrl: './product-variant-upsert.component.scss'
})
export class ProductVariantUpsertComponent implements OnInit {
  private dialogRef = inject(MatDialogRef<ProductVariantUpsertComponent>);
  protected data = inject<ProductVariantDialogData>(MAT_DIALOG_DATA);
  private api = inject(ProductVariantsApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  form?: FormGroup<ProductVariantForm>;
  isEditMode = false;
  /** true dok čekamo backend – dugme Sačuvaj je tada onemogućeno */
  isSaving = false;
  /** opšta poruka sa backenda (npr. 409) iznad forme */
  errorMessage: string | null = null;

  ngOnInit(): void {
    this.isEditMode = this.data.mode === 'edit';

    if (this.isEditMode && this.data.id) {
      // IZMJENA: učitaj varijantu pa popuni formu
      this.api.getById(this.data.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (v) => {
          this.form = this.createForm();
          this.form.patchValue({
            productId: v.productId,
            size: v.size ?? '',
            color: v.color ?? '',
            dimension: v.dimension ?? '',
            price: v.price,
            stockQuantity: v.stockQuantity,
            isEnabled: v.isEnabled
          });
        },
        error: () => {
          this.toaster.error(this.translate.instant('PRODUCT_VARIANTS.ERROR_LOAD'));
          this.dialogRef.close(false);
        }
      });
    } else {
      // DODAVANJE: prazna forma
      this.form = this.createForm();
    }
  }

  /** Definicija forme: svako polje + njegovi validatori. */
  private createForm(): FormGroup<ProductVariantForm> {
    return new FormGroup<ProductVariantForm>(
      {
        productId: new FormControl<number | null>(null, [Validators.required]),
        size: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
        color: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(30)] }),
        dimension: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(30)] }),
        price: new FormControl<number | null>(null, [
          Validators.required,
          Validators.min(0.01),
          Validators.max(10000),
          AppValidators.maxDecimals(2)
        ]),
        
        stockQuantity: new FormControl<number|null>(null,
            [Validators.required,
                Validators.min(0),
                AppValidators.integer
            ]),
        isEnabled: new FormControl(true, { nonNullable: true })
      },
      { validators: sizeColorOrDimension } // pravilo za CIJELU formu, ne za jedno polje
    );
  }

  onSubmit(): void {
    if (!this.form || this.isSaving) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched(); // prikaži sve greške
      return;
    }

    const c = this.form.controls;
    const command: UpsertProductVariantCommand = {
      productId: c.productId.value!,
      size: c.size.value.trim() || null, // prazno → null, kao Clean na backendu
      color: c.color.value.trim() || null,
      dimension: c.dimension.value.trim() || null,
      price: Number(c.price.value),
      stockQuantity: Number(c.stockQuantity.value),
      isEnabled: c.isEnabled.value
    };

    const request$: Observable<unknown> = this.isEditMode
      ? this.api.update(this.data.id!, command)
      : this.api.create(command);

    this.isSaving = true;
    this.errorMessage = null;

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.dialogRef.close(true), // uspjeh → zatvori, lista prikaže toast
      error: (err) => {
        this.isSaving = false; // vrati dugme da korisnik može ispraviti i pokušati opet
        this.errorMessage = applyServerErrors(this.form!, err);
        this.toaster.error(this.errorMessage ?? this.translate.instant('COMMON.ERROR'));
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }
}