import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Observable } from 'rxjs';
import { DesignTemplatesApiService } from '../../../../../api-services/design-templates/design-templates-api.service';
import { UpsertDesignTemplateCommand } from '../../../../../api-services/design-templates/design-templates-api.model';
import { ListPersonalizationTypesQueryDto } from '../../../../../api-services/personalization-types/personalization-types-api.model';
import { applyServerErrors } from '../../../../../core/forms/server-errors';
import { ErrorDto } from '../../../../../core/models/error-dto';
import { getErrorMessage } from '../../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../../core/services/toaster.service';

export interface DesignTemplateDialogData {
  mode: 'create' | 'edit';
  id?: number;
  /** vrste personalizacije za izbor (učitane na listi, da se ne učitavaju ponovo) */
  personalizationTypes: ListPersonalizationTypesQueryDto[];
}

/** Ista ograničenja kao na backendu (DesignTemplateEntity.Constraints, UploadDesignTemplateImageCommand). */
const NAME_MAX_LENGTH = 100;
const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_IMAGE_SIZE_BYTES = 2 * 1024 * 1024;

interface DesignTemplateForm {
  name: FormControl<string>;
  personalizationTypeId: FormControl<number | null>;
  /** URL slike sa servera; puni se nakon uploada (korisnik ga ne kuca) */
  imageUrl: FormControl<string>;
  isEnabled: FormControl<boolean>;
}

/**
 * Dijalog za dodavanje i izmjenu gotovog motiva.
 * Slika: odabir fajla → provjera na klijentu → upload ODMAH (POST /DesignTemplates/image)
 * → dobijeni imageUrl ide u formu → "Sačuvaj" šalje motiv sa tim URL-om.
 */
@Component({
  selector: 'app-design-template-upsert',
  standalone: false,
  templateUrl: './design-template-upsert.component.html',
  styleUrl: './design-template-upsert.component.scss'
})
export class DesignTemplateUpsertComponent implements OnInit {
  private dialogRef = inject(MatDialogRef<DesignTemplateUpsertComponent>);
  protected data = inject<DesignTemplateDialogData>(MAT_DIALOG_DATA);
  private api = inject(DesignTemplatesApiService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly nameMaxLength = NAME_MAX_LENGTH;
  readonly accept = ALLOWED_IMAGE_TYPES.join(',');
  readonly maxImageSizeMb = MAX_IMAGE_SIZE_BYTES / 1024 / 1024;

  form?: FormGroup<DesignTemplateForm>;
  isEditMode = false;
  isLoading = false;
  isUploading = false;
  /** opšta poruka sa backenda (npr. 409), iznad forme */
  errorMessage: string | null = null;
  /** greška slike (provjera na klijentu ili sa servera) */
  imageError: string | null = null;

  ngOnInit(): void {
    this.isEditMode = this.data.mode === 'edit';

    if (this.isEditMode && this.data.id) {
      this.load(this.data.id);
    } else {
      this.form = this.createForm();
    }
  }

  private load(id: number): void {
    this.isLoading = true;

    this.api.getById(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (template) => {
        this.form = this.createForm(template.name, template.personalizationTypeId, template.imageUrl, template.isEnabled);
        this.isLoading = false;
      },
      error: () => {
        this.toaster.error(this.translate.instant('DESIGN_TEMPLATES.ERROR_LOAD'));
        this.dialogRef.close(false);
      }
    });
  }

  private createForm(
    name = '',
    personalizationTypeId: number | null = null,
    imageUrl = '',
    isEnabled = true
  ): FormGroup<DesignTemplateForm> {
    return new FormGroup<DesignTemplateForm>({
      name: new FormControl(name, {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]
      }),
      personalizationTypeId: new FormControl(personalizationTypeId, [Validators.required]),
      imageUrl: new FormControl(imageUrl, { nonNullable: true, validators: [Validators.required] }),
      isEnabled: new FormControl(isEnabled, { nonNullable: true })
    });
  }

  /** Odabran fajl: provjera tipa i veličine na klijentu, pa upload na server. */
  onFileSelected(input: HTMLInputElement): void {
    const file = input.files?.[0] ?? null;
    input.value = ''; // isti fajl se može ponovo odabrati
    this.imageError = null;

    if (!file || !this.form) {
      return;
    }
    if (!ALLOWED_IMAGE_TYPES.includes(file.type)) {
      this.imageError = this.translate.instant('VALIDATION.FILE_TYPE', { types: 'JPG, PNG, WEBP' });
      return;
    }
    if (file.size > MAX_IMAGE_SIZE_BYTES) {
      this.imageError = this.translate.instant('VALIDATION.FILE_SIZE', { max: this.maxImageSizeMb });
      return;
    }

    this.isUploading = true;
    this.api.uploadImage(file).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ imageUrl }) => {
        this.isUploading = false;
        this.form!.controls.imageUrl.setValue(imageUrl);
        this.form!.controls.imageUrl.markAsTouched();
      },
      error: (err: HttpErrorResponse) => {
        this.isUploading = false;
        // greška validacije je na polju "file"; inače opšta poruka
        const fileFieldError = (err.error as Partial<ErrorDto> | null)?.errors?.find(
          (e) => e.field?.toLowerCase() === 'file'
        );
        this.imageError = fileFieldError?.message ?? getErrorMessage(err);
      }
    });
  }

  onSubmit(): void {
    if (!this.form || this.isLoading || this.isUploading) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const c = this.form.controls;
    const command: UpsertDesignTemplateCommand = {
      name: c.name.value.trim(),
      imageUrl: c.imageUrl.value,
      personalizationTypeId: c.personalizationTypeId.value!,
      isEnabled: c.isEnabled.value
    };

    // create vraća { id }, update ne vraća ništa → zajednički tip Observable<unknown>
    const request$: Observable<unknown> = this.isEditMode
      ? this.api.update(this.data.id!, command)
      : this.api.create(command);

    this.isLoading = true;
    this.errorMessage = null;

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.dialogRef.close(true),
      error: (err) => {
        this.isLoading = false;
        this.errorMessage = applyServerErrors(this.form!, err);
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }
}
