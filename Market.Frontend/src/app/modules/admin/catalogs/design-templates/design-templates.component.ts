import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, map, switchMap, tap } from 'rxjs';
import { DesignTemplatesApiService } from '../../../../api-services/design-templates/design-templates-api.service';
import {
  ListDesignTemplatesQueryDto,
  ListDesignTemplatesRequest
} from '../../../../api-services/design-templates/design-templates-api.model';
import { PersonalizationTypesApiService } from '../../../../api-services/personalization-types/personalization-types-api.service';
import {
  ListPersonalizationTypesQueryDto,
  ListPersonalizationTypesRequest
} from '../../../../api-services/personalization-types/personalization-types-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { DialogHelperService } from '../../../shared/services/dialog-helper.service';
import { DialogButton } from '../../../shared/models/dialog-config.model';
import {
  DesignTemplateDialogData,
  DesignTemplateUpsertComponent
} from './design-template-upsert/design-template-upsert.component';

/**
 * Gotovi motivi – lista (/admin/design-templates).
 * Filter po vrsti personalizacije, pretraga, filter po statusu, straničenje.
 * Dodavanje i izmjena (sa uploadom slike) u dijalogu.
 */
@Component({
  selector: 'app-design-templates',
  standalone: false,
  templateUrl: './design-templates.component.html',
  styleUrl: './design-templates.component.scss'
})
export class DesignTemplatesComponent
  extends BaseListPagedComponent<ListDesignTemplatesQueryDto, ListDesignTemplatesRequest>
  implements OnInit
{
  private api = inject(DesignTemplatesApiService);
  private typesApi = inject(PersonalizationTypesApiService);
  private dialog = inject(MatDialog);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['image', 'name', 'personalizationTypeName', 'isEnabled', 'actions'];

  /** vrste personalizacije za filter i za formu */
  personalizationTypes: ListPersonalizationTypesQueryDto[] = [];

  readonly typeControl = new FormControl<number | null>(null);
  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly enabledControl = new FormControl<boolean | null>(null);

  constructor() {
    super();
    this.request = new ListDesignTemplatesRequest();
  }

  ngOnInit(): void {
    this.loadPersonalizationTypes();
    this.initList();

    this.typeControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((typeId) => {
      this.request.personalizationTypeId = typeId;
      this.goToFirstPage();
    });

    this.searchControl.valueChanges
      .pipe(
        map((value) => value.trim()),
        debounceTime(400),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((search) => {
        this.request.search = search || null;
        this.goToFirstPage();
      });

    this.enabledControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((onlyEnabled) => {
      this.request.onlyEnabled = onlyEnabled;
      this.goToFirstPage();
    });
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api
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

  onCreate(): void {
    this.openDialog({ mode: 'create', personalizationTypes: this.personalizationTypes }, 'DESIGN_TEMPLATES.CREATED');
  }

  onEdit(template: ListDesignTemplatesQueryDto): void {
    this.openDialog(
      { mode: 'edit', id: template.id, personalizationTypes: this.personalizationTypes },
      'DESIGN_TEMPLATES.UPDATED'
    );
  }

  onDelete(template: ListDesignTemplatesQueryDto): void {
    this.dialogHelper
      .confirmDelete(template.name, 'DESIGN_TEMPLATES.DELETE_MESSAGE')
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(template.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('DESIGN_TEMPLATES.DELETED'));
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  /** Slika koja ne postoji na serveru → sakrij je, ostaje ikonica iza nje. */
  onImageError(event: Event): void {
    (event.target as HTMLImageElement).style.visibility = 'hidden';
  }

  /** Sve vrste (i neaktivne – admin može imati motiv za vrstu koju je privremeno isključio). */
  private loadPersonalizationTypes(): void {
    const request = new ListPersonalizationTypesRequest();
    request.paging.pageSize = 100;

    this.typesApi
      .list(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => (this.personalizationTypes = response.items),
        error: (err) => this.toaster.error(getErrorMessage(err))
      });
  }

  private openDialog(data: DesignTemplateDialogData, successKey: string): void {
    this.dialog
      .open(DesignTemplateUpsertComponent, { width: '560px', maxWidth: '95vw', data })
      .afterClosed()
      .subscribe((saved: boolean) => {
        if (saved) {
          this.toaster.success(this.translate.instant(successKey));
          this.loadPagedData();
        }
      });
  }

  private goToFirstPage(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }
}
