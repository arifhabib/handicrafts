import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  GetPersonalizationTypeByIdQueryDto,
  ListPersonalizationTypesRequest,
  ListPersonalizationTypesResponse,
  UpsertPersonalizationTypeCommand
} from './personalization-types-api.model';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';

/**
 * Poziva PersonalizationTypesController na backendu.
 * Jedina klasa koja zna URL-ove – komponente pozivaju samo ove metode.
 */
@Injectable({
  providedIn: 'root',
})
export class PersonalizationTypesApiService {
  private readonly baseUrl = `${environment.apiUrl}/PersonalizationTypes`;
  private http = inject(HttpClient);

  /** GET /PersonalizationTypes?search=..&sortBy=..&paging.page=.. */
  list(request?: ListPersonalizationTypesRequest): Observable<ListPersonalizationTypesResponse> {
    const params = request ? buildHttpParams(request as any) : undefined;
    return this.http.get<ListPersonalizationTypesResponse>(this.baseUrl, { params });
  }

  /** GET /PersonalizationTypes/{id} */
  getById(id: number): Observable<GetPersonalizationTypeByIdQueryDto> {
    return this.http.get<GetPersonalizationTypeByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /PersonalizationTypes → { id } */
  create(payload: UpsertPersonalizationTypeCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /PersonalizationTypes/{id} */
  update(id: number, payload: UpsertPersonalizationTypeCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /PersonalizationTypes/{id} (soft delete na backendu) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
