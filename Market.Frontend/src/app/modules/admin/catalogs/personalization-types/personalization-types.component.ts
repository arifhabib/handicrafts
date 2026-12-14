import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { Sort } from '@angular/material/sort';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, distinctUntilChanged, filter, map, switchMap, tap } from 'rxjs';
import { PersonalizationTypesApiService } from '../../../../api-services/personalization-types/personalization-types-api.service';
import {
  ListPersonalizationTypesQueryDto,
  ListPersonalizationTypesRequest,
  PersonalizationTypeSortColumn
} from '../../../../api-services/personalization-types/personalization-types-api.model';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../../core/services/toaster.service';
import { DialogHelperService } from '../../../shared/services/dialog-helper.service';
import { DialogButton } from '../../../shared/models/dialog-config.model';
import {
  PersonalizationTypeDialogData,
  PersonalizationTypeUpsertComponent
} from './personalization-type-upsert/personalization-type-upsert.component';

/**
 * Vrste personalizacije – lista (/admin/personalization-types).
 * Pretraga, filter po statusu, sortiranje klikom na kolonu (radi se na BACKENDU), straničenje.
 * Dodavanje i izmjena u dijalogu (PersonalizationTypeUpsertComponent).
 */
@Component({
  selector: 'app-personalization-types',
  standalone: false,
  templateUrl: './personalization-types.component.html',
  styleUrl: './personalization-types.component.scss'
})
export class PersonalizationTypesComponent
  extends BaseListPagedComponent<ListPersonalizationTypesQueryDto, ListPersonalizationTypesRequest>
  implements OnInit
{
  private api = inject(PersonalizationTypesApiService);
  private dialog = inject(MatDialog);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);
  private destroyRef = inject(DestroyRef);

  readonly displayedColumns = ['name', 'priceKm', 'productionDays', 'content', 'isEnabled', 'actions'];

  readonly searchControl = new FormControl('', { nonNullable: true });
  /** null = sve, true = aktivne, false = neaktivne */
  readonly enabledControl = new FormControl<boolean | null>(null);

  constructor() {
    super();
    this.request = new ListPersonalizationTypesRequest();
  }

  ngOnInit(): void {
    this.initList();

    // pretraga krene 400 ms nakon zadnjeg slova (ne šaljemo zahtjev za svako slovo)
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

    this.enabledControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((onlyEnabled) => {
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

  /**
   * Klik na naslov kolone (matSort). Tabela NE sortira sama sebe:
   * šaljemo sortBy/sortDirection backendu, koji sortira u bazi prije straničenja.
   */
  onSortChange(sort: Sort): void {
    this.request.sortBy = sort.active as PersonalizationTypeSortColumn;
    this.request.sortDirection = sort.direction === 'desc' ? 'desc' : 'asc';
    this.goToFirstPage();
  }

  onCreate(): void {
    this.openDialog({ mode: 'create' }, 'PERSONALIZATION_TYPES.CREATED');
  }

  onEdit(type: ListPersonalizationTypesQueryDto): void {
    this.openDialog({ mode: 'edit', id: type.id }, 'PERSONALIZATION_TYPES.UPDATED');
  }

  onDelete(type: ListPersonalizationTypesQueryDto): void {
    this.dialogHelper
      .confirmDelete(type.name, 'PERSONALIZATION_TYPES.DELETE_MESSAGE')
      .pipe(
        filter((result) => result?.button === DialogButton.DELETE),
        tap(() => this.startLoading()),
        switchMap(() => this.api.delete(type.id))
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('PERSONALIZATION_TYPES.DELETED'));
          this.loadPagedData();
        },
        error: (err) => {
          this.stopLoading();
          this.toaster.error(getErrorMessage(err));
        }
      });
  }

  private openDialog(data: PersonalizationTypeDialogData, successKey: string): void {
    this.dialog
      .open(PersonalizationTypeUpsertComponent, { width: '560px', maxWidth: '95vw', data })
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
