import { HttpErrorResponse } from '@angular/common/http';

export type CategoryStatus = 'Open' | 'Funded' | 'Purchased';

export interface ProductDetails {
  title: string;
  url: string | null;
  store: string | null;
  brand: string | null;
  imageUrl: string | null;
  price: number;
  shipping: number;
}

export interface Option extends ProductDetails {
  id: string;
  totalPrice: number;
}

export interface Contribution {
  id: string;
  type: 'Money' | 'Purchase';
  status: 'Pending' | 'Confirmed' | 'Cancelled';
  contributorName: string;
  message: string | null;
  amount: number;
  optionTitle: string | null;
  createdAtUtc: string;
}

export interface PublicCategory {
  id: string;
  name: string;
  status: CategoryStatus;
  progressPercent: number;
  goal: number;
  remaining: number;
  options: Option[];
}

export interface PublicEvent {
  name: string;
  description: string | null;
  date: string | null;
  progressPercent: number;
  categories: PublicCategory[];
}

export interface OwnerCategory extends Omit<PublicCategory, 'remaining'> {
  raised: number;
  contributions: Contribution[];
}

export interface OwnerEvent extends Omit<PublicEvent, 'categories'> {
  id: string;
  pixKey: string | null;
  shareToken: string;
  categories: OwnerCategory[];
}

export interface EventSummary {
  id: string;
  name: string;
  date: string | null;
  progressPercent: number;
  categoryCount: number;
}

export function errorMessage(error: HttpErrorResponse): string {
  if (error.status === 429) return 'Muitas tentativas. Aguarde um minuto.';
  return error.error?.detail ?? 'Não foi possível concluir. Tente novamente.';
}
