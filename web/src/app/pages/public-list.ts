import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { errorMessage, Option, PublicCategory, PublicEvent } from '../core/models';
import { STATUS_LABEL, UI } from '../core/ui';
import { ContributeData, ContributeDialog } from './contribute-dialog';

@Component({
  imports: [...UI, CurrencyPipe, DatePipe],
  template: `
    <main class="page">
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (event(); as event) {
        <h1>{{ event.name }}</h1>
        @if (event.date) {
          <p class="muted">{{ event.date | date: 'dd/MM/yyyy' }}</p>
        }
        @if (event.description) {
          <p>{{ event.description }}</p>
        }
        <mat-progress-bar [value]="event.progressPercent" aria-label="Progresso geral" />
        <p>{{ event.progressPercent }}% da lista já foi presenteada</p>

        @for (category of event.categories; track category.id) {
          <mat-card class="card stack">
            <div class="row spread">
              <h2>{{ category.name }}</h2>
              <span class="badge">{{ labels[category.status] }}</span>
            </div>
            <mat-progress-bar
              [value]="category.progressPercent"
              [attr.aria-label]="'Progresso de ' + category.name"
            />
            <div class="row spread">
              <span class="muted">{{ category.progressPercent }}%</span>
              @if (category.status === 'Open' && category.goal > 0) {
                <button matButton="filled" (click)="open(category, null)">Contribuir</button>
              }
            </div>
            <div>
              @for (option of category.options; track option.id) {
                <div class="option">
                  @if (option.imageUrl) {
                    <img [src]="option.imageUrl" alt="" referrerpolicy="no-referrer" />
                  }
                  <div class="info">
                    @if (option.url) {
                      <a [href]="option.url" target="_blank" rel="noopener noreferrer">{{
                        option.title
                      }}</a>
                    } @else {
                      {{ option.title }}
                    }
                    <div class="muted">
                      {{ option.store }} {{ option.brand }} · {{ option.totalPrice | currency }}
                    </div>
                  </div>
                  @if (category.status === 'Open') {
                    <button matButton="tonal" (click)="open(category, option)">Comprei este</button>
                  }
                </div>
              }
            </div>
          </mat-card>
        } @empty {
          <p class="muted">Esta lista ainda não tem itens.</p>
        }
      }
    </main>
  `,
})
export class PublicList implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);

  readonly token = input.required<string>();
  protected readonly event = signal<PublicEvent | null>(null);
  protected readonly error = signal('');
  protected readonly labels = STATUS_LABEL;

  ngOnInit() {
    this.load();
  }

  open(category: PublicCategory, option: Option | null) {
    this.dialog
      .open<ContributeDialog, ContributeData, PublicEvent>(ContributeDialog, {
        data: { token: this.token(), category, option },
        width: '480px',
      })
      .afterClosed()
      // Recarrega mesmo ao cancelar: outra pessoa pode ter contribuído enquanto isso.
      .subscribe(() => this.load());
  }

  private load() {
    this.http.get<PublicEvent>(`/api/public/events/${this.token()}`).subscribe({
      next: (event) => this.event.set(event),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
