import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { forkJoin, of } from 'rxjs';
import { ProductsApiService } from '../../../api-services/products/products-api.service';
import { GetProductByIdQueryDto } from '../../../api-services/products/products-api.models';
import { ProductVariantsApiService } from '../../../api-services/product-variants/product-variants-api.service';
import { GetProductVariantByIdQueryDto } from '../../../api-services/product-variants/product-variants-api.model';
import { PersonalizationTypesApiService } from '../../../api-services/personalization-types/personalization-types-api.service';
import { GetPersonalizationTypeByIdQueryDto } from '../../../api-services/personalization-types/personalization-types-api.model';
import { DesignTemplatesApiService } from '../../../api-services/design-templates/design-templates-api.service';
import {
  ListDesignTemplatesQueryDto,
  ListDesignTemplatesRequest
} from '../../../api-services/design-templates/design-templates-api.model';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { AuthFacadeService } from '../../../core/services/auth/auth-facade.service';
import { CartService } from '../../../core/services/cart/cart.service';
import { ToasterService } from '../../../core/services/toaster.service';

/** Odakle dolazi slika dizajna: bez slike, gotov motiv ili vlastita slika kupca. */
export type DesignSource = 'none' | 'template' | 'image';

/** Najveća slika koju kupac smije poslati (isto kao na serveru). */
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

/** Dizajn mora imati bar nešto (tekst, motiv ili sliku); odabrani izvor slike mora biti popunjen. */
function designValidator(control: AbstractControl): ValidationErrors | null {
  const text = (control.get('text')?.value as string | null)?.trim();
  const source = control.get('source')?.value as DesignSource;
  const templateId = control.get('designTemplateId')?.value as number | null;
  const imageUrl = control.get('imageUrl')?.value as string | null;

  if (source === 'template' && !templateId) {
    return { templateRequired: true };
  }
  if (source === 'image' && !imageUrl) {
    return { imageRequired: true };
  }
  if (!text && source === 'none') {
    return { designRequired: true };
  }
  return null;
}

/**
 * Dizajner personalizovanog proizvoda (/personalize/:id?variantId=..&quantity=..).
 *
 * Korak 1 – proizvod i opcije (izabrane na stranici proizvoda).
 * Korak 2 – dizajn: tekst i/ili gotov motiv ili vlastita slika (šta je dozvoljeno, kaže vrsta personalizacije).
 * Korak 3 – pregled, cijena i rok izrade → u korpu.
 *
 * Nedovršen dizajn se čuva u sessionStorage, pa ostaje i nakon prijave (login → nazad ovdje).
 */
@Component({
  selector: 'app-designer',
  standalone: false,
  templateUrl: './designer.component.html',
  styleUrl: './designer.component.scss'
})
export class DesignerComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private productsApi = inject(ProductsApiService);
  private variantsApi = inject(ProductVariantsApiService);
  private typesApi = inject(PersonalizationTypesApiService);
  private templatesApi = inject(DesignTemplatesApiService);
  private cart = inject(CartService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);
  protected auth = inject(AuthFacadeService);

  product?: GetProductByIdQueryDto;
  variant: GetProductVariantByIdQueryDto | null = null;
  personalizationType?: GetPersonalizationTypeByIdQueryDto;
  templates: ListDesignTemplatesQueryDto[] = [];
  quantity = 1;

  isLoading = true;
  errorMessage: string | null = null;

  /** slanje slike kupca */
  isUploading = false;
  uploadError: string | null = null;

  readonly maxImageMb = MAX_IMAGE_BYTES / 1024 / 1024;

  designForm = new FormGroup(
    {
      text: new FormControl('', { nonNullable: true }),
      source: new FormControl<DesignSource>('none', { nonNullable: true }),
      designTemplateId: new FormControl<number | null>(null),
      imageUrl: new FormControl<string | null>(null)
    },
    { validators: designValidator }
  );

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

          const templatesRequest = new ListDesignTemplatesRequest();
          templatesRequest.personalizationTypeId = product.personalizationTypeId;
          templatesRequest.onlyEnabled = true;
          templatesRequest.paging.pageSize = 100;

          // vrsta personalizacije, gotovi motivi i (ako je izabrana) varijanta – paralelno
          forkJoin({
            type: this.typesApi.getById(product.personalizationTypeId),
            templates: this.templatesApi.list(templatesRequest),
            variant: variantId ? this.variantsApi.getById(variantId) : of(null)
          })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
              next: ({ type, templates, variant }) => {
                if (!type.isEnabled) {
                  this.fail('DESIGNER.NOT_PERSONALIZABLE');
                  return;
                }
                // varijanta iz adrese mora pripadati ovom proizvodu
                this.variant = variant && variant.productId === product.id ? variant : null;
                this.personalizationType = type;
                this.templates = templates.items;
                this.setupForm(type);
                this.isLoading = false;
              },
              error: (err) => this.fail(getErrorMessage(err))
            });
        },
        error: (err) => this.fail(getErrorMessage(err))
      });
  }

  // === Korak 1 ===

  get variantLabel(): string | null {
    if (!this.variant) {
      return null;
    }
    return [this.variant.size, this.variant.color, this.variant.dimension].filter((x) => !!x).join(' / ');
  }

  /** cijena jednog komada bez personalizacije: varijante, ako je izabrana, inače proizvoda */
  get basePrice(): number {
    return this.variant?.price ?? this.product?.price ?? 0;
  }

  // === Korak 2 ===

  get allowsText(): boolean {
    return !!this.personalizationType?.allowsText;
  }

  get allowsImage(): boolean {
    return !!this.personalizationType?.allowsImage;
  }

  get maxTextLength(): number {
    return this.personalizationType?.maxTextLength ?? 0;
  }

  get selectedTemplate(): ListDesignTemplatesQueryDto | null {
    const id = this.designForm.controls.designTemplateId.value;
    return this.templates.find((t) => t.id === id) ?? null;
  }

  selectTemplate(template: ListDesignTemplatesQueryDto): void {
    this.designForm.patchValue({ designTemplateId: template.id });
  }

  /** prijava pa nazad u dizajner (isti proizvod, varijanta i količina; dizajn je u sessionStorage) */
  get loginQueryParams(): { returnUrl: string } {
    return { returnUrl: this.router.url };
  }

  /**
   * Slika kupca: prvo brza provjera u browseru (format, veličina, širina),
   * pa slanje na server, koji iste stvari provjerava ponovo i vraća URL.
   */
  async onImageSelected(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    input.value = ''; // ista datoteka se može izabrati ponovo
    if (!file || !this.personalizationType) {
      return;
    }

    this.uploadError = null;
    if (!IMAGE_TYPES.includes(file.type)) {
      this.uploadError = this.translate.instant('DESIGNER.IMAGE_FORMAT');
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      this.uploadError = this.translate.instant('DESIGNER.IMAGE_TOO_LARGE', { mb: this.maxImageMb });
      return;
    }

    const minWidth = this.personalizationType.minImageWidthPx;
    const width = await readImageWidth(file);
    if (minWidth && width !== null && width < minWidth) {
      this.uploadError = this.translate.instant('DESIGNER.IMAGE_TOO_SMALL', { width, min: minWidth });
      return;
    }

    this.isUploading = true;
    this.typesApi
      .uploadImage(this.personalizationType.id, file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ imageUrl }) => {
          this.isUploading = false;
          this.designForm.patchValue({ imageUrl });
        },
        error: (err) => {
          this.isUploading = false;
          this.uploadError = getErrorMessage(err);
        }
      });
  }

  removeImage(): void {
    this.designForm.patchValue({ imageUrl: null });
  }

  // === Korak 3 ===

  get personalizationPrice(): number {
    return this.personalizationType?.priceKm ?? 0;
  }

  /** cijena jednog personalizovanog komada */
  get unitPrice(): number {
    return this.basePrice + this.personalizationPrice;
  }

  get totalPrice(): number {
    return this.unitPrice * this.quantity;
  }

  /** slika u pregledu: motiv ili vlastita slika (samo ono što je izabrano) */
  get previewImageUrl(): string | null {
    const value = this.designForm.getRawValue();
    if (value.source === 'template') {
      return this.selectedTemplate?.imageUrl ?? null;
    }
    if (value.source === 'image') {
      return value.imageUrl;
    }
    return null;
  }

  get previewText(): string {
    return this.designForm.controls.text.value.trim();
  }

  addToCart(): void {
    if (!this.product || !this.personalizationType || this.designForm.invalid) {
      this.designForm.markAllAsTouched();
      return;
    }

    const value = this.designForm.getRawValue();
    const template = value.source === 'template' ? this.selectedTemplate : null;

    this.cart.addPersonalized(
      this.product,
      this.quantity,
      this.variant ? { id: this.variant.id, label: this.variantLabel ?? '', price: this.variant.price } : null,
      {
        designId: newDesignId(),
        personalizationTypeId: this.personalizationType.id,
        typeName: this.personalizationType.name,
        priceKm: this.personalizationType.priceKm,
        productionDays: this.personalizationType.productionDays,
        text: this.previewText || null,
        imageUrl: value.source === 'image' ? value.imageUrl : null,
        designTemplateId: template?.id ?? null,
        designTemplateName: template?.name ?? null,
        designTemplateImageUrl: template?.imageUrl ?? null
      }
    );

    this.clearDraft();
    this.toaster.success(this.translate.instant('CART.ADDED', { name: this.product.name }), 2000);
    this.router.navigate(['/cart']);
  }

  // === pomoćne ===

  /** Validatori zavise od vrste personalizacije (dužina teksta), pa se postavljaju tek kad stigne. */
  private setupForm(type: GetPersonalizationTypeByIdQueryDto): void {
    const text = this.designForm.controls.text;
    if (type.allowsText && type.maxTextLength) {
      text.setValidators(Validators.maxLength(type.maxTextLength));
    }
    if (!type.allowsText) {
      text.disable();
    }

    this.restoreDraft(type);

    this.designForm.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.saveDraft());
  }

  private get draftKey(): string {
    return `designer_draft_${this.product?.id}`;
  }

  private saveDraft(): void {
    try {
      sessionStorage.setItem(this.draftKey, JSON.stringify(this.designForm.getRawValue()));
    } catch {
      // sessionStorage nije dostupan → dizajn traje do napuštanja stranice
    }
  }

  /** vraća nedovršen dizajn, ali samo ono što ova vrsta i dalje dozvoljava */
  private restoreDraft(type: GetPersonalizationTypeByIdQueryDto): void {
    try {
      const draft = JSON.parse(sessionStorage.getItem(this.draftKey) ?? 'null');
      if (!draft) {
        return;
      }
      const templateOk = this.templates.some((t) => t.id === draft.designTemplateId);
      this.designForm.patchValue({
        text: type.allowsText && typeof draft.text === 'string' ? draft.text : '',
        source:
          draft.source === 'template' && templateOk
            ? 'template'
            : draft.source === 'image' && type.allowsImage
              ? 'image'
              : 'none',
        designTemplateId: templateOk ? draft.designTemplateId : null,
        imageUrl: type.allowsImage && typeof draft.imageUrl === 'string' ? draft.imageUrl : null
      });
    } catch {
      // pokvaren draft → počinje se od praznog dizajna
    }
  }

  private clearDraft(): void {
    try {
      sessionStorage.removeItem(this.draftKey);
    } catch {
      // nije bitno
    }
  }

  private fail(message: string): void {
    this.errorMessage = message;
    this.isLoading = false;
  }
}

/** Širina slike u pikselima (browser je učita iz datoteke); null ako se ne može pročitati. */
function readImageWidth(file: File): Promise<number | null> {
  return new Promise((resolve) => {
    const url = URL.createObjectURL(file);
    const image = new Image();
    image.onload = () => {
      URL.revokeObjectURL(url);
      resolve(image.naturalWidth);
    };
    image.onerror = () => {
      URL.revokeObjectURL(url);
      resolve(null); // odluku prepuštamo serveru
    };
    image.src = url;
  });
}

function newDesignId(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}
