import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TranslationService } from '../../core/i18n/translation.service';
import { AppIconComponent } from '../../shared/ui/icon.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, AppIconComponent],
  template: `
    <div class="login-page" [attr.dir]="i18n.dir()">
      <div class="login-card">
        <div class="login-header">
          <div class="brand-mark">P+</div>
          <h1>{{ i18n.t('app.title') }}</h1>
          <p>{{ i18n.t('app.subtitle') }}</p>
        </div>

        @if (errorMessage()) {
          <div class="error-banner">{{ errorMessage() }}</div>
        }

        <form (ngSubmit)="onSubmit()" class="login-form">
          <div class="field">
            <label for="email">{{ i18n.lang() === 'ar' ? 'البريد الإلكتروني' : 'Email' }}</label>
            <input
              id="email"
              name="email"
              type="email"
              [(ngModel)]="email"
              required
              placeholder="owner@alshifa.local"
            />
          </div>

          <div class="field">
            <label for="password">{{ i18n.lang() === 'ar' ? 'كلمة المرور' : 'Password' }}</label>
            <input
              id="password"
              name="password"
              type="password"
              [(ngModel)]="password"
              required
              placeholder="••••••••"
            />
          </div>

          <button type="submit" class="btn-login" [disabled]="loading()">
            @if (loading()) {
              {{ i18n.lang() === 'ar' ? 'جاري تسجيل الدخول...' : 'Signing in...' }}
            } @else {
              {{ i18n.lang() === 'ar' ? 'تسجيل الدخول' : 'Sign In' }}
            }
          </button>
        </form>

        <div class="login-footer">
          <button type="button" class="btn-lang" (click)="i18n.toggleLanguage()">
            <app-icon name="globe" [size]="16" />
            {{ i18n.t('topbar.language') }}
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .login-page {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      background: linear-gradient(135deg, #0f2537 0%, #0d9488 100%);
      padding: 20px;
      font-family: system-ui, -apple-system, 'Segoe UI', Roboto, 'Noto Sans Arabic', sans-serif;
    }

    .login-card {
      width: 100%;
      max-width: 420px;
      background: #ffffff;
      border-radius: 16px;
      padding: 32px;
      box-shadow: 0 20px 40px rgba(0, 0, 0, 0.25);
    }

    .login-header {
      text-align: center;
      margin-bottom: 24px;
    }

    .brand-mark {
      width: 48px;
      height: 48px;
      margin: 0 auto 12px;
      border-radius: 12px;
      background: linear-gradient(135deg, #0d9488, #10b981);
      color: #ffffff;
      font-size: 1.2rem;
      font-weight: 800;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .login-header h1 {
      margin: 0 0 6px;
      font-size: 1.5rem;
      color: #0f2537;
    }

    .login-header p {
      margin: 0;
      font-size: 0.88rem;
      color: #64748b;
    }

    .error-banner {
      background: #fee2e2;
      color: #991b1b;
      border: 1px solid #fecaca;
      padding: 10px 12px;
      border-radius: 8px;
      font-size: 0.875rem;
      margin-bottom: 16px;
    }

    .login-form {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .field {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .field label {
      font-size: 0.875rem;
      font-weight: 600;
      color: #0f2537;
    }

    .field input {
      padding: 11px 14px;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.95rem;
    }

    .btn-login {
      margin-top: 6px;
      padding: 12px;
      border: none;
      border-radius: 10px;
      background: #0f2537;
      color: #ffffff;
      font-size: 1rem;
      font-weight: 700;
      cursor: pointer;
    }

    .btn-login:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

    .login-footer {
      margin-top: 20px;
      text-align: center;
    }

    .btn-lang {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      border: 1px solid #cbd5e1;
      background: #f8fafc;
      color: #0f2537;
      border-radius: 8px;
      padding: 6px 14px;
      cursor: pointer;
      font-size: 0.85rem;
    }
  `]
})
export class LoginComponent {
  protected readonly i18n = inject(TranslationService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected email = '';
  protected password = '';
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected onSubmit(): void {
    if (!this.email.trim() || !this.password) return;
    this.loading.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.email.trim(), this.password).subscribe({
      next: () => {
        this.loading.set(false);
        void this.router.navigate(['/dashboard']);
      },
      error: () => {
        this.loading.set(false);
        this.errorMessage.set(
          this.i18n.lang() === 'ar'
            ? 'البريد الإلكتروني أو كلمة المرور غير صحيحة أو الخادم غير متصل.'
            : 'Invalid email or password, or backend server is unreachable.'
        );
      }
    });
  }
}

