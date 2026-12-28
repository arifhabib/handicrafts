import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { OrdersApiService } from '../../../api-services/orders/orders-api.service';
import { ListOrdersQueryDto, ListOrdersRequest } from '../../../api-services/orders/orders-api.models';
import { OrderStatusHelper } from '../../../api-services/orders/order-status.helper';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { CurrencyService } from '../../../core/services/currency/currency.service';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { filter, switchMap } from 'rxjs';
import { TranslateService } from '@ngx-translate/core';
import { OrderStatusType } from '../../../api-services/orders/orders-api.models';
import { ToasterService } from '../../../core/services/toaster.service';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';
import { DialogButton } from '../../shared/models/dialog-config.model';


/**
 * Moje narudžbe (/client/orders). Backend kupcu vraća samo njegove narudžbe.
 */
@Component({
  selector: 'app-client-orders',
  standalone: false,
  templateUrl: './client-orders.component.html',
  styleUrl: './client-orders.component.scss'
})
export class ClientOrdersComponent
  extends BaseListPagedComponent<ListOrdersQueryDto, ListOrdersRequest>
  implements OnInit
{
  private ordersApi = inject(OrdersApiService);
  private destroyRef = inject(DestroyRef);
  protected currency = inject(CurrencyService);
  private dialogHelper = inject(DialogHelperService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  statusFilter: OrderStatusType|null=null;
  readonly statuses = OrderStatusHelper.getAllStatuses();

  /** naziv, boja i ikona statusa – na jednom mjestu za cijelu aplikaciju */
  protected readonly statusHelper = OrderStatusHelper;

  readonly displayedColumns = ['referenceNumber', 'orderedAt', 'status', 'totalAmount', 'actions'];

  constructor() {
    super();
    this.request = new ListOrdersRequest();
  }

  ngOnInit(): void {
    this.initList();
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.ordersApi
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

  /**promjena filtera uvijek vrati na prvu stranicu */
onStatusFilterChange(status:OrderStatusType|null):void {
  this.statusFilter=status;
  this.request.status=status;
  this.request.paging.page=1;
  this.loadPagedData();
}

onCancel(order:ListOrdersQueryDto, event: Event):void{
  event.stopPropagation(); /**da klik ne otvori detalje, cijeli red je link */

this.dialogHelper
      .confirm('CLIENT.ORDERS.CANCEL_TITLE', 'CLIENT.ORDERS.CANCEL_MESSAGE', { number: order.referenceNumber })
      .pipe(
        filter((result) => result?.button === DialogButton.YES),
        switchMap(() => this.ordersApi.cancel(order.id)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: () => {
          this.toaster.success(this.translate.instant('CLIENT.ORDERS.CANCELLED'));
          this.loadPagedData();
        },
        error: (err) => this.toaster.error(getErrorMessage(err))
      });

    }

}
