import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  GetProductVariantByIdQueryDto,
  ListProductVariantsRequest,
  ListProductVariantsResponse,
  UpsertProductVariantCommand,
  ProductVariantOptionsDto
} from './product-variants-api.model';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';

/** Poziva ProductVariantsController na backendu. */
@Injectable({
  providedIn: 'root',
})
export class ProductVariantsApiService {
  private readonly baseUrl = `${environment.apiUrl}/ProductVariants`;
  private http = inject(HttpClient);

 
  list(request?: ListProductVariantsRequest): Observable<ListProductVariantsResponse> {
    const params = request ? buildHttpParams(request as any) : undefined;
    return this.http.get<ListProductVariantsResponse>(this.baseUrl, { params });
  }

  /** GET /ProductVariants/{id} */
  getById(id: number): Observable<GetProductVariantByIdQueryDto> {
    return this.http.get<GetProductVariantByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /ProductVariants → { id } */
  create(payload: UpsertProductVariantCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /ProductVariants/{id} */
  update(id: number, payload: UpsertProductVariantCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /ProductVariants/{id} (soft delete) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /** GET /ProductVariants/options – veličine i boje za filtere u katalogu */
  options(): Observable<ProductVariantOptionsDto> {
    return this.http.get<ProductVariantOptionsDto>(`${this.baseUrl}/options`);
  }
}
