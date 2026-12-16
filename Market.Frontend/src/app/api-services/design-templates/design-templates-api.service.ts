import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  GetDesignTemplateByIdQueryDto,
  ListDesignTemplatesRequest,
  ListDesignTemplatesResponse,
  UploadDesignTemplateImageResponse,
  UpsertDesignTemplateCommand
} from './design-templates-api.model';
import { buildHttpParams } from '../../core/models/build-http-params';
import { CreatedResponse } from '../../core/models/created-response';

/** Poziva DesignTemplatesController na backendu. */
@Injectable({
  providedIn: 'root',
})
export class DesignTemplatesApiService {
  private readonly baseUrl = `${environment.apiUrl}/DesignTemplates`;
  private http = inject(HttpClient);

  /** GET /DesignTemplates?personalizationTypeId=..&search=..&paging.page=.. */
  list(request?: ListDesignTemplatesRequest): Observable<ListDesignTemplatesResponse> {
    const params = request ? buildHttpParams(request as any) : undefined;
    return this.http.get<ListDesignTemplatesResponse>(this.baseUrl, { params });
  }

  /** GET /DesignTemplates/{id} */
  getById(id: number): Observable<GetDesignTemplateByIdQueryDto> {
    return this.http.get<GetDesignTemplateByIdQueryDto>(`${this.baseUrl}/${id}`);
  }

  /** POST /DesignTemplates → { id } */
  create(payload: UpsertDesignTemplateCommand): Observable<CreatedResponse> {
    return this.http.post<CreatedResponse>(this.baseUrl, payload);
  }

  /** PUT /DesignTemplates/{id} */
  update(id: number, payload: UpsertDesignTemplateCommand): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, payload);
  }

  /** DELETE /DesignTemplates/{id} (soft delete) */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /**
   * POST /DesignTemplates/image (multipart/form-data, polje "file") → { imageUrl }
   * Slika se šalje PRIJE snimanja motiva; dobijeni imageUrl ide u formu.
   * Content-Type sa "boundary" postavlja browser sam kad je tijelo FormData.
   */
  uploadImage(file: File): Observable<UploadDesignTemplateImageResponse> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<UploadDesignTemplateImageResponse>(`${this.baseUrl}/image`, formData);
  }
}
