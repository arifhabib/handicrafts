import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === QUERIES (READ) ===

/** Kolone po kojima backend dozvoljava sortiranje (ListPersonalizationTypesQuery.SortColumns). */
export type PersonalizationTypeSortColumn = 'name' | 'priceKm' | 'productionDays';
export type SortDirection = 'asc' | 'desc';

/**
 * Query parameters for GET /PersonalizationTypes
 * Corresponds to: ListPersonalizationTypesQuery.cs
 */
export class ListPersonalizationTypesRequest extends BasePagedQuery {
  search?: string | null;
  /** null = sve, true = samo aktivne, false = samo neaktivne */
  onlyEnabled?: boolean | null;
  sortBy: PersonalizationTypeSortColumn = 'name';
  sortDirection: SortDirection = 'asc';
}

/**
 * Response item for GET /PersonalizationTypes
 * Corresponds to: ListPersonalizationTypesQueryDto.cs
 */
export interface ListPersonalizationTypesQueryDto {
  id: number;
  name: string;
  priceKm: number;
  productionDays: number;
  allowsText: boolean;
  allowsImage: boolean;
  isEnabled: boolean;
}

/**
 * Response for GET /PersonalizationTypes/{id}
 * Corresponds to: GetPersonalizationTypeByIdQueryDto.cs
 */
export interface GetPersonalizationTypeByIdQueryDto {
  id: number;
  name: string;
  description: string | null;
  priceKm: number;
  productionDays: number;
  allowsText: boolean;
  allowsImage: boolean;
  maxTextLength: number | null;
  minImageWidthPx: number | null;
  isEnabled: boolean;
}

/**
 * Response for POST /PersonalizationTypes/{id}/image (slika kupca u dizajneru)
 * Corresponds to: UploadPersonalizationImageCommandDto.cs
 */
export interface UploadPersonalizationImageResponse {
  imageUrl: string;
  /** širina slike u px, pročitana na serveru */
  widthPx: number;
}

export type ListPersonalizationTypesResponse = PageResult<ListPersonalizationTypesQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Body for POST /PersonalizationTypes and PUT /PersonalizationTypes/{id}
 * Corresponds to: CreatePersonalizationTypeCommand.cs / UpdatePersonalizationTypeCommand.cs
 */
export interface UpsertPersonalizationTypeCommand {
  name: string;
  description: string | null;
  priceKm: number;
  productionDays: number;
  allowsText: boolean;
  allowsImage: boolean;
  maxTextLength: number | null;
  minImageWidthPx: number | null;
  isEnabled: boolean;
}
