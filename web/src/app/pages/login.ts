import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../core/auth';
import { errorMessage } from '../core/models';
import { UI } from '../core/ui';

@Component({
  imports: [...UI, RouterLink],
  template: `
    <main class="page narrow">
      <h1>{{ creating() ? 'Criar conta' : 'Entrar' }}</h1>
      <form class="stack" [formGroup]="form" (ngSubmit)="submit()">
        @if (creating()) {
          <mat-form-field
            ><mat-label>Nome</mat-label><input matInput formControlName="name" autocomplete="name"
          /></mat-form-field>
        }
        <mat-form-field
          ><mat-label>E-mail</mat-label
          ><input matInput type="email" formControlName="email" autocomplete="email"
        /></mat-form-field>
        <mat-form-field>
          <mat-label>Senha</mat-label>
          <input
            matInput
            type="password"
            formControlName="password"
            [autocomplete]="creating() ? 'new-password' : 'current-password'"
          />
          @if (creating()) {
            <mat-hint>Pelo menos 8 caracteres</mat-hint>
          }
        </mat-form-field>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <button matButton="filled" [disabled]="busy()">
          {{ creating() ? 'Criar conta' : 'Entrar' }}
        </button>
      </form>
      <div class="row spread">
        <button matButton (click)="creating.set(!creating()); error.set('')">
          {{ creating() ? 'Já tenho conta' : 'Criar conta' }}
        </button>
        <a matButton routerLink="/recuperar-senha">Esqueci a senha</a>
      </div>
    </main>
  `,
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: '',
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly creating = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  submit() {
    if (this.form.invalid) return this.form.markAllAsTouched();

    const { name, email, password } = this.form.getRawValue();
    this.busy.set(true);
    (this.creating()
      ? this.auth.register(name, email, password)
      : this.auth.login(email, password)
    ).subscribe({
      next: () => void this.router.navigate(['/eventos']),
      error: (e: HttpErrorResponse) => {
        this.error.set(errorMessage(e));
        this.busy.set(false);
      },
    });
  }
}
