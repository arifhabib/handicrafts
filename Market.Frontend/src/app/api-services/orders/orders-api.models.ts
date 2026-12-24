import { PageResult } from '../../core/models/paging/page-result';
import { BasePagedQuery } from '../../core/models/paging/base-paged-query';

// === ENUMS ===

/**
 * Order status enum
 * Corresponds to: OrderStatusType.cs
 */
export enum OrderStatusType {
  /** Order is created but not yet confirmed */
  Draft = 1,
  /** Order is confirmed and awaiting payment */
  Confirmed = 2,
  /** Payment received and order is being processed */
  Paid = 3,
  /** Order has been shipped or delivered */
  Completed = 4,
  /** Order has been cancelled */
  Cancelled = 5
}

// === QUERIES (READ) ===

/**
 * Query parameters for GET /Orders
 * Corresponds to: ListOrdersQuery.cs
 */
export class ListOrdersRequest extends BasePagedQuery {
  search?: string | null;
  /**
   * Filter po statusu. Šalje se kao broj (?status=3) – API serijalizuje enume kao brojeve.
   * null/undefined → parametar se ne šalje (sve narudžbe).
   */
  status?: OrderStatusType | null;
  // Future filters: dateFrom?, dateTo?, userId?
  constructor() {
    super();
  }
}

/**
 * Query parameters for GET /Orders/with-items
 * Corresponds to: ListOrdersWithItemsQuery.cs
 */
export class ListOrdersWithItemsRequest extends BasePagedQuery {
  search?: string | null;
}

/**
 * User info in list response
 */
export interface ListOrdersQueryDtoUser {
  userFirstname: string | null;
  userLastname: string | null;
  /** adresa iz profila kupca (registracija / "Moj profil"); null = kupac je nije unio */
  userAddress: string | null;
  /** grad iz profila kupca; null = kupac ga nije unio */
  userCity: string | null;
}

/**
 * Response item for GET /Orders
 * Corresponds to: ListOrdersQueryDto.cs
 */
export interface ListOrdersQueryDto {
  id: number;
  referenceNumber: string | null;
  user: ListOrdersQueryDtoUser;
  orderedAtUtc: string; // ISO date string
  paidAtUtc: string | null; // ISO date string
  status: OrderStatusType;
  totalAmount: number;
  note: string | null;
}

/**
 * Product info in order items
 */
export interface ListOrdersWithItemsQueryDtoItemProduct {
  id: number;
  name: string | null;
  price: number;
}

/**
 * Order item in list with items
 */
export interface ListOrdersWithItemsQueryDtoItem {
  id: number;
  product: ListOrdersWithItemsQueryDtoItemProduct;
  quantity: number;
  unitPrice: number;
  discountPercent: number;
  discountAmount: number;
  subtotal: number;
  total: number;
}

/**
 * User info in list with items response
 */
export interface ListOrdersWithItemsQueryDtoUser {
  userFirstname: string | null;
  userLastname: string | null;
  /** adresa iz profila kupca (registracija / "Moj profil"); null = kupac je nije unio */
  userAddress: string | null;
  /** grad iz profila kupca; null = kupac ga nije unio */
  userCity: string | null;
}

/**
 * Response item for GET /Orders/with-items
 * Corresponds to: ListOrdersWithItemsQueryDto.cs
 */
export interface ListOrdersWithItemsQueryDto {
  id: number;
  referenceNumber: string | null;
  user: ListOrdersWithItemsQueryDtoUser;
  orderedAtUtc: string; // ISO date string
  paidAtUtc: string | null; // ISO date string
  status: OrderStatusType;
  totalAmount: number;
  note: string | null;
  items: ListOrdersWithItemsQueryDtoItem[];
}

/**
 * User info in GetById response
 */
export interface GetByIdOrderQueryDtoUser {
  userFirstname: string | null;
  userLastname: string | null;
  /** adresa iz profila kupca (registracija / "Moj profil"); null = kupac je nije unio */
  userAddress: string | null;
  /** grad iz profila kupca; null = kupac ga nije unio */
  userCity: string | null;
}

/**
 * Product info in GetById order item
 */
export interface GetByIdOrderQueryDtoItemProduct {
  productId: number;
  productName: string | null;
  productCategoryName: string | null;
}

/**
 * Order item in GetById response
 */
export interface GetByIdOrderQueryDtoItem {
  id: number;
  product: GetByIdOrderQueryDtoItemProduct;
  quantity: number;
  unitPrice: number;
  /** udio, ne procenat: 0.05 = 5 % (prikaz: {{ x | percent }}); null = bez popusta */
  discountPercent: number | null;
  discountAmount: number | null;
  subtotal: number;
  total: number;
  /** "M / crna" ili null za proizvod bez varijanti */
  variantLabel: string | null;
  /** dizajn personalizovane stavke ili null */
  personalization: GetByIdOrderQueryDtoItemPersonalization | null;
}

/**
 * Dizajn personalizovane stavke (GetById)
 * Corresponds to: GetByIdOrderQueryDtoItemPersonalization
 */
export interface GetByIdOrderQueryDtoItemPersonalization {
  personalizationTypeId: number;
  typeName: string;
  text: string | null;
  /** vlastita slika kupca (/uploads/personalizations/...) */
  imageUrl: string | null;
  designTemplateName: string | null;
  designTemplateImageUrl: string | null;
  /** cijena personalizacije po komadu u trenutku narudžbe (već u unitPrice) */
  price: number | null;
}

/**
 * Response for GET /Orders/{id}
 * Corresponds to: GetOrderByIdQueryDto.cs
 */
export interface GetOrderByIdQueryDto {
  id: number;
  referenceNumber: string | null;
  user: GetByIdOrderQueryDtoUser;
  orderedAtUtc: string; // ISO date string
  paidAtUtc: string | null; // ISO date string
  status: OrderStatusType;
  totalAmount: number;
  note: string | null;
  items: GetByIdOrderQueryDtoItem[];
  /** obećani rok izrade (ISO), postavlja se pri potvrdi */
  readyByDate: string | null;
  /** razlog odbijanja koji je radnja dala kupcu */
  rejectionReason: string | null;
  /** najduži rok izrade personalizacije u danima (0 = nema personalizacije); najraniji rok = danas + ovo */
  maxProductionDays: number;
  /** promjene statusa, najstarija prva */
  statusHistory: GetByIdOrderQueryDtoStatusChange[];
}

/**
 * Jedna promjena statusa narudžbe (GetById)
 */
export interface GetByIdOrderQueryDtoStatusChange {
  /** null za prvi zapis (narudžba kreirana) */
  fromStatus: OrderStatusType | null;
  toStatus: OrderStatusType;
  changedAtUtc: string;
  changedByName: string | null;
  note: string | null;
}

/**
 * Paged response for GET /Orders
 */
export type ListOrdersResponse = PageResult<ListOrdersQueryDto>;

/**
 * Paged response for GET /Orders/with-items
 */
export type ListOrdersWithItemsResponse = PageResult<ListOrdersWithItemsQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Order item for create command
 */
export interface CreateOrderCommandItem {
  productId: number;
  quantity: number;
  /** obavezna za proizvod s varijantama */
  productVariantId?: number | null;
  /** personalizacija – obavezna za personalizovani proizvod (vrsta + tekst, slika ili motiv) */
  personalizationTypeId?: number | null;
  personalizationText?: string | null;
  personalizationImageUrl?: string | null;
  designTemplateId?: number | null;
}

/**
 * Command for POST /Orders
 * Corresponds to: CreateOrderCommand.cs
 */
export interface CreateOrderCommand {
  note?: string | null;
  /** bar jedna stavka; ista obična stavka (proizvod + varijanta) samo jednom, personalizovane uvijek posebno */
  items: CreateOrderCommandItem[];
}

/**
 * Command for PUT /Orders/{id}/confirm – radnja potvrđuje narudžbu na čekanju
 */
export interface ConfirmOrderCommand {
  /** datum (YYYY-MM-DD); ne prije danas + maxProductionDays */
  readyByDate: string;
  note?: string | null;
}

/**
 * Command for PUT /Orders/{id}/reject – radnja odbija narudžbu uz razlog (10–500 znakova)
 */
export interface RejectOrderCommand {
  reason: string;
}

/**
 * Order item for update command
 */
export interface UpdateOrderCommandItem {
  /** 0 = nova stavka; > 0 = postojeća stavka ove narudžbe. Stavke koje se ne pošalju se brišu. */
  id: number;
  productId: number;
  /** cijeli broj > 0 */
  quantity: number;
}

/**
 * Command for PUT /Orders/{id}
 * Corresponds to: UpdateOrderCommand.cs
 */
export interface UpdateOrderCommand {
  note?: string | null;
  /** bar jedna stavka, bez ponavljanja istog proizvoda; samo narudžba u statusu Draft */
  items: UpdateOrderCommandItem[];
}
