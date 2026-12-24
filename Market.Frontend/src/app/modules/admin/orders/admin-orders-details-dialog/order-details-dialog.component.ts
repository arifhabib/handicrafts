import {Component, inject, Inject} from '@angular/core';
import {FormControl, FormGroup, Validators} from '@angular/forms';
import {GetOrderByIdQueryDto, OrderStatusType} from '../../../../api-services/orders/orders-api.models';
import {applyServerErrors} from '../../../../core/forms/server-errors';
import {ToasterService} from '../../../../core/services/toaster.service';
import { OrderStatusHelper } from '../../../../api-services/orders/order-status.helper';
import {MAT_DIALOG_DATA, MatDialogRef} from '@angular/material/dialog';
import {TranslateService} from '@ngx-translate/core';
import {OrdersApiService} from '../../../../api-services/orders/orders-api.service';

export interface OrderDetailsDialogData {
  orderId: number;
}

@Component({
  selector: 'app-admin-orders-details-dialog',
  standalone: false,
  templateUrl: './order-details-dialog.component.html',
  styleUrl: './order-details-dialog.component.scss',
})
export class OrderDetailsDialogComponent {
  private ordersApi = inject(OrdersApiService);
  private dialogRef = inject(MatDialogRef<OrderDetailsDialogComponent>);
  private translate = inject(TranslateService);
  private toaster = inject(ToasterService);

  order?: GetOrderByIdQueryDto;
  isLoading = false;
  errorMessage: string | null = null;

  // === Potvrda / odbijanje narudžbe na čekanju ===

  /** koji obrazac je otvoren ispod detalja */
  action: 'none' | 'confirm' | 'reject' = 'none';
  isSaving = false;
  actionError: string | null = null;
  /** true kad je status promijenjen – lista se poslije zatvaranja osvježi */
  private changed = false;
  /** najraniji rok: danas + najduži rok izrade personalizacije */
  minReadyDate = new Date();

  confirmForm = new FormGroup({
    readyByDate: new FormControl<Date | null>(null, Validators.required),
    note: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] })
  });

  rejectForm = new FormGroup({
    reason: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(10), Validators.maxLength(500)]
    })
  });

  constructor(@Inject(MAT_DIALOG_DATA) public data: OrderDetailsDialogData) {}

  ngOnInit(): void {
    this.loadOrderDetails();
  }

  private loadOrderDetails(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.ordersApi.getById(this.data.orderId).subscribe({
      next: (order) => {
        this.order = order;
        this.isLoading = false;
        this.minReadyDate = addDays(startOfToday(), order.maxProductionDays);
      },
      error: (err) => {
        this.errorMessage = this.translate.instant('ORDERS.DETAILS.LOAD_ERROR');
        this.isLoading = false;
        console.error('Load order details error:', err);
      }
    });
  }

  // === Status Helpers ===

  getStatusLabel(status: OrderStatusType): string {
    return OrderStatusHelper.getLabel(status);
  }

  getStatusIcon(status: OrderStatusType): string {
    return OrderStatusHelper.getIcon(status);
  }

  getStatusClass(status: OrderStatusType): string {
    return OrderStatusHelper.getColorClass(status);
  }

  // === Display Helpers ===

  getCustomerName(): string {
    if (!this.order) return '';
    return `${this.order.user.userFirstname} ${this.order.user.userLastname}`;
  }

  get isPending(): boolean {
    return this.order?.status === OrderStatusType.Draft;
  }

  /** odbiti se može i potvrđena narudžba dok nije plaćena */
  get canReject(): boolean {
    return this.isPending || this.order?.status === OrderStatusType.Confirmed;
  }

  // === Actions ===

  openConfirm(): void {
    this.action = 'confirm';
    this.actionError = null;
    this.confirmForm.reset({ readyByDate: this.minReadyDate, note: '' });
  }

  openReject(): void {
    this.action = 'reject';
    this.actionError = null;
    this.rejectForm.reset({ reason: '' });
  }

  cancelAction(): void {
    this.action = 'none';
    this.actionError = null;
  }

  submitConfirm(): void {
    this.confirmForm.markAllAsTouched();
    const value = this.confirmForm.getRawValue();
    if (!this.order || this.confirmForm.invalid || !value.readyByDate || this.isSaving) {
      return;
    }

    this.isSaving = true;
    this.actionError = null;
    this.ordersApi
      .confirm(this.order.id, {
        readyByDate: toIsoDate(value.readyByDate),
        note: value.note.trim() || null
      })
      .subscribe({
        next: () => this.afterAction('ORDERS.DECISION.CONFIRMED'),
        error: (err) => {
          this.isSaving = false;
          this.actionError = applyServerErrors(this.confirmForm, err);
        }
      });
  }

  submitReject(): void {
    this.rejectForm.markAllAsTouched();
    if (!this.order || this.rejectForm.invalid || this.isSaving) {
      return;
    }

    this.isSaving = true;
    this.actionError = null;
    this.ordersApi
      .reject(this.order.id, { reason: this.rejectForm.controls.reason.value.trim() })
      .subscribe({
        next: () => this.afterAction('ORDERS.DECISION.REJECTED'),
        error: (err) => {
          this.isSaving = false;
          this.actionError = applyServerErrors(this.rejectForm, err);
        }
      });
  }

  private afterAction(messageKey: string): void {
    this.isSaving = false;
    this.changed = true;
    this.action = 'none';
    this.toaster.success(this.translate.instant(messageKey));
    this.loadOrderDetails();
  }

  onClose(): void {
    this.dialogRef.close(this.changed);
  }

  retry(): void {
    this.loadOrderDetails();
  }
}

function startOfToday(): Date {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
}

function addDays(date: Date, days: number): Date {
  const d = new Date(date);
  d.setDate(d.getDate() + days);
  return d;
}

/** lokalni datum kao "YYYY-MM-DD" (toISOString bi zbog vremenske zone mogao vratiti prethodni dan) */
function toIsoDate(date: Date): string {
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${m}-${d}`;
}
