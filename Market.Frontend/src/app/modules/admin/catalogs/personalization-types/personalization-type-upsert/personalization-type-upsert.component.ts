import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Observable } from 'rxjs';
import { PersonalizationTypesApiService } from '../../../../../api-services/personalization-types/personalization-types-api.service';
import { UpsertPersonalizationTypeCommand } from '../../../../../api-services/personalization-types/personalization-types-api.model';
import { applyServerErrors } from '../../../../../core/forms/server-errors';
import { ToasterService } from '../../../../../core/services/toaster.service';
import {
  PersonalizationTypeForm,
  PersonalizationTypeFormService
} from '../services/personalization-type-form.service';

export interface PersonalizationTypeDialogData {
  mode: 'create' | 'edit';
  id?: number;
}

/**
 * Dijalog za dodavanje i izmjenu vrste personalizacije.
 * Zatvara se sa true kad je snimanje uspjelo (lista tada osvježi podatke).
 */
@Component({
  selector: 'app-personalization-type-upsert',
  standalone: false,
  templateUrl: './personalization-type-upsert.component.html',
  styleUrl: './personalization-type-upsert.component.scss',
  providers: [PersonalizationTypeFormService]
})
export class PersonalizationTypeUpsertComponent implements OnInit {
  private dialogRef = inject(MatDialogRef<PersonalizationTypeUpsertComponent>);
  private data = inject<PersonalizationTypeDialogData>(MAT_DIALOG_DATA);
  private api = inject(PersonalizationTypesApiService);
  protected formService = inject(PersonalizationTypeFormService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  form?: FormGroup<PersonalizationTypeForm>;
  isLoading = false;
  /** opšta poruka sa backenda (npr. 409 – naziv već postoji), prikazuje se iznad forme */
  errorMessage: string | null = null;
  isEditMode = false;

  ngOnInit(): void {
    this.isEditMode = this.data.mode === 'edit';

    if (this.isEditMode && this.data.id) {
      this.load(this.data.id);
    } else {
      this.form = this.formService.createForm();
    }
  }

  private load(id: number): void {
    this.isLoading = true;

    this.api.getById(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (type) => {
        this.form = this.formService.createForm(type);
        this.isLoading = false;
      },
      error: () => {
        this.toaster.error(this.translate.instant('PERSONALIZATION_TYPES.ERROR_LOAD'));
        this.dialogRef.close(false);
      }
    });
  }

  onSubmit(): void {
    if (!this.form || this.isLoading) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const command = this.toCommand(this.form);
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
        // greške polja (400) idu ispod polja, opšta poruka (409) iznad forme; dijalog ostaje otvoren
        this.errorMessage = applyServerErrors(this.form!, err);
      }
    });
  }

  onCancel(): void {
    this.dialogRef.close(false);
  }

  /** Forma → komanda za backend. Ograničenje se šalje samo za ono što je dozvoljeno. */
  private toCommand(form: FormGroup<PersonalizationTypeForm>): UpsertPersonalizationTypeCommand {
    const c = form.controls;
    const description = c.description.value.trim();

    return {
      name: c.name.value.trim(),
      description: description || null,
      priceKm: Number(c.priceKm.value),
      productionDays: Number(c.productionDays.value),
      allowsText: c.allowsText.value,
      allowsImage: c.allowsImage.value,
      maxTextLength: c.allowsText.value ? Number(c.maxTextLength.value) : null,
      minImageWidthPx: c.allowsImage.value ? Number(c.minImageWidthPx.value) : null,
      isEnabled: c.isEnabled.value
    };
  }
}
