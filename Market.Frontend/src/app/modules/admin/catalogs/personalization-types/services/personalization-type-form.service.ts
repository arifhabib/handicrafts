import { Injectable } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { GetPersonalizationTypeByIdQueryDto } from '../../../../../api-services/personalization-types/personalization-types-api.model';
import { AppValidators } from '../../../../../core/forms/validators';

/** Tipizirana forma vrste personalizacije. */
export interface PersonalizationTypeForm {
  name: FormControl<string>;
  description: FormControl<string>;
  priceKm: FormControl<number | null>;
  productionDays: FormControl<number | null>;
  allowsText: FormControl<boolean>;
  allowsImage: FormControl<boolean>;
  maxTextLength: FormControl<number | null>;
  minImageWidthPx: FormControl<number | null>;
  isEnabled: FormControl<boolean>;
}

/**
 * Pravi formu i drži ograničenja – ista kao PersonalizationTypeEntity.Constraints na backendu.
 * Frontend provjere su samo za udobnost korisnika; backend validator je taj koji odlučuje (400).
 */
@Injectable()
export class PersonalizationTypeFormService {
  readonly nameMaxLength = 100;
  readonly descriptionMaxLength = 500;
  readonly priceMin = 0.01;
  readonly priceMax = 10000;
  readonly daysMin = 1;
  readonly daysMax = 60;
  readonly textMin = 1;
  readonly textMax = 200;
  readonly widthMin = 100;
  readonly widthMax = 10000;

  createForm(type?: GetPersonalizationTypeByIdQueryDto): FormGroup<PersonalizationTypeForm> {
    const form = new FormGroup<PersonalizationTypeForm>(
      {
        name: new FormControl(type?.name ?? '', {
          nonNullable: true,
          validators: [Validators.required, Validators.maxLength(this.nameMaxLength)]
        }),
        description: new FormControl(type?.description ?? '', {
          nonNullable: true,
          validators: [Validators.maxLength(this.descriptionMaxLength)]
        }),
        priceKm: new FormControl<number | null>(type?.priceKm ?? null, [
          Validators.required,
          Validators.min(this.priceMin),
          Validators.max(this.priceMax),
          AppValidators.maxDecimals(2)
        ]),
        productionDays: new FormControl<number | null>(type?.productionDays ?? null, [
          Validators.required,
          Validators.min(this.daysMin),
          Validators.max(this.daysMax),
          AppValidators.integer
        ]),
        allowsText: new FormControl(type?.allowsText ?? true, { nonNullable: true }),
        allowsImage: new FormControl(type?.allowsImage ?? true, { nonNullable: true }),
        maxTextLength: new FormControl<number | null>(type?.maxTextLength ?? null, [
          Validators.required,
          Validators.min(this.textMin),
          Validators.max(this.textMax),
          AppValidators.integer
        ]),
        minImageWidthPx: new FormControl<number | null>(type?.minImageWidthPx ?? null, [
          Validators.required,
          Validators.min(this.widthMin),
          Validators.max(this.widthMax),
          AppValidators.integer
        ]),
        isEnabled: new FormControl(type?.isEnabled ?? true, { nonNullable: true })
      },
      { validators: textOrImageRequired }
    );

    // Ograničenje teksta/slike ima smisla samo kad je tekst/slika dozvoljena:
    // isključena kontrola (disable) se ne validira i ne ulazi u form.value.
    this.toggleControl(form.controls.maxTextLength, form.controls.allowsText.value);
    this.toggleControl(form.controls.minImageWidthPx, form.controls.allowsImage.value);
    form.controls.allowsText.valueChanges.subscribe((allowed) =>
      this.toggleControl(form.controls.maxTextLength, allowed)
    );
    form.controls.allowsImage.valueChanges.subscribe((allowed) =>
      this.toggleControl(form.controls.minImageWidthPx, allowed)
    );

    return form;
  }

  private toggleControl(control: AbstractControl, enabled: boolean): void {
    if (enabled) {
      control.enable({ emitEvent: false });
    } else {
      control.disable({ emitEvent: false });
    }
  }
}

/** Ista poslovna logika kao na backendu: mora biti dozvoljen tekst, slika ili oboje. */
const textOrImageRequired: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const allowsText = group.get('allowsText')?.value;
  const allowsImage = group.get('allowsImage')?.value;
  return allowsText || allowsImage ? null : { textOrImageRequired: true };
};
