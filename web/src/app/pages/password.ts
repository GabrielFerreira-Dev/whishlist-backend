import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Auth } from '../core/auth';
import { errorMessage } from '../core/models';
import { UI } from '../core/ui';

@Component({
  imports: [...UI, RouterLink],
  template: `
    <main class="page narrow stack">
      <h1>Recuperar senha</h1>
      @if (sent()) {
        <p>
          Se existir uma conta com este e-mail, você receberá um link para criar uma nova senha.
        </p>
      } @else {
        <mat-form-field
          ><mat-label>E-mail</mat-label><input matInput type="email" [formControl]="email"
        /></mat-form-field>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <button matButton="filled" (click)="submit()">Enviar link</button>
      }
      <a matButton routerLink="/entrar">Voltar</a>
    </main>
  `,
})
export class ForgotPassword {
  private readonly auth = inject(Auth);
  protected readonly email = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.email],
  });
  protected readonly sent = signal(false);
  protected readonly error = signal('');

  submit() {
    if (this.email.invalid) return this.email.markAsTouched();
    this.auth.forgot(this.email.value).subscribe({
      next: () => this.sent.set(true),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}

@Component({
  imports: [...UI, RouterLink],
  template: `
    <main class="page narrow stack">
      <h1>Nova senha</h1>
      @if (done()) {
        <p>Senha alterada.</p>
      } @else {
        <mat-form-field>
          <mat-label>Nova senha</mat-label>
          <input matInput type="password" [formControl]="password" autocomplete="new-password" />
          <mat-hint>Pelo menos 8 caracteres</mat-hint>
        </mat-form-field>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <button matButton="filled" (click)="submit()">Salvar</button>
      }
      <a matButton routerLink="/entrar">Ir para o login</a>
    </main>
  `,
})
export class ResetPassword {
  private readonly auth = inject(Auth);
  readonly token = input('');
  protected readonly password = new FormControl('', { nonNullable: true });
  protected readonly done = signal(false);
  protected readonly error = signal('');

  submit() {
    this.auth.reset(this.token(), this.password.value).subscribe({
      next: () => this.done.set(true),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
