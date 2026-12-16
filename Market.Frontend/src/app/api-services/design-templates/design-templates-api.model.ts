import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === QUERIES (READ) ===

/**
 * Query parameters for GET /DesignTemplates
 * Corresponds to: ListDesignTemplatesQuery.cs
 */
export class ListDesignTemplatesRequest extends BasePagedQuery {
  /** samo motivi jedne vrste personalizacije; null = sve vrste */
  personalizationTypeId?: number | null;
  search?: string | null;
  /** null = svi, true = aktivni, false = neaktivni */
  onlyEnabled?: boolean | null;
}

/**
 * Response item for GET /DesignTemplates
 * Corresponds to: ListDesignTemplatesQueryDto.cs
 */
export interface ListDesignTemplatesQueryDto {
  id: number;
  name: string;
  imageUrl: string;
  personalizationTypeId: number;
  personalizationTypeName: string;
  isEnabled: boolean;
}

/**
 * Response for GET /DesignTemplates/{id}
 * Corresponds to: GetDesignTemplateByIdQueryDto.cs
 */
export interface GetDesignTemplateByIdQueryDto {
  id: number;
  name: string;
  imageUrl: string;
  personalizationTypeId: number;
  personalizationTypeName: string;
  isEnabled: boolean;
}

export type ListDesignTemplatesResponse = PageResult<ListDesignTemplatesQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Body for POST /DesignTemplates and PUT /DesignTemplates/{id}
 * Corresponds to: CreateDesignTemplateCommand.cs / UpdateDesignTemplateCommand.cs
 */
export interface UpsertDesignTemplateCommand {
  name: string;
  imageUrl: string;
  personalizationTypeId: number;
  isEnabled: boolean;
}

/** Response for POST /DesignTemplates/image */
export interface UploadDesignTemplateImageResponse {
  imageUrl: string;
}
