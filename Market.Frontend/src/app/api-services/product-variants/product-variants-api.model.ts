import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === QUERIES (READ) ===

/**
 * Query parameters for GET /ProductVariants
 * Corresponds to: ListProductVariantsQuery.cs
 */
export class ListProductVariantsRequest extends BasePagedQuery {
  /** samo vraijante jedne vrste personalizacije; null = sve vrste */
  productId?: number | null;
  /** null = svi, true = aktivni, false = neaktivni */
  onlyEnabled?: boolean | null;
}

/**
 * Response item for GET /ProductVariants
 * Corresponds to: ListProductVariantsQueryDto.cs
 */
export interface ListProductVariantsQueryDto {
  id: number;
  productId: number;
  productName: string;
  size: string|null;
  color: string|null;
  dimension: string|null;
  price: number;
  stockQuantity: number;
  isEnabled: boolean;
}

/**
 * Response for GET /ProductVariants/{id}
 * Corresponds to: GetProductVariantByIdQueryDto.cs
 */
export interface GetProductVariantByIdQueryDto {
  id: number;
  productId: number;
  productName: string;
  size: string|null;
  color: string|null;
  dimension: string|null;
  price: number;
  stockQuantity: number;
  isEnabled: boolean;
}

/**
 * Response for GET /ProductVariants/options
 * Corresponds to: GetProductVariantOptionsQueryDto.cs
 */
export interface ProductVariantOptionsDto {
  sizes: string[];
  colors: string[];
}

export type ListProductVariantsResponse = PageResult<ListProductVariantsQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Body for POST /ProductVariants and PUT /ProductVariants/{id}
 * Corresponds to: CreateProductVariantCommand.cs / UpdateProductVariantCommand.cs
 */
export interface UpsertProductVariantCommand {
  productId:number;
    size: string|null;
  color: string|null;
  dimension: string|null;
  price: number;
  stockQuantity: number;
  isEnabled: boolean;
}

