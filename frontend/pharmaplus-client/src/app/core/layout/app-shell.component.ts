import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AppIconComponent, IconName } from '../../shared/ui/icon.component';
import { AuthService } from '../auth/auth.service';
import { TranslationService } from '../i18n/translation.service';

interface NavItem {
  labelKey: string;
  route: string;
  icon: IconName;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, AppIconComponent],
  template: `
    <div class="shell" [attr.dir]="i18n.dir()">
      <aside class="sidebar" [class.collapsed]="sidebarCollapsed()">
        <div class="brand">
          <div class="brand-mark">P+</div>
          @if (!sidebarCollapsed()) {
            <div class="brand-text">
              <div class="brand-title">{{ i18n.t('app.title') }}</div>
              <div class="brand-sub">Enterprise ERP</div>
            </div>
          }
        </div>

        <nav class="nav-list">
          @for (item of navItems; track item.route) {
            <a
              class="nav-item"
              [routerLink]="item.route"
              routerLinkActive="active"
              [title]="i18n.t(item.labelKey)"
            >
              <span class="nav-icon"><app-icon [name]="item.icon" [size]="18" /></span>
              @if (!sidebarCollapsed()) {
                <span class="nav-label">{{ i18n.t(item.labelKey) }}</span>
              }
            </a>
          }
        </nav>
      </aside>

      <div class="main-area">
        <header class="topbar">
          <div class="topbar-start">
            <button type="button" class="btn-icon" (click)="toggleSidebar()" aria-label="Toggle Menu">
              <app-icon name="menu" [size]="18" />
            </button>
            <span class="branch-badge">
              <app-icon name="branch" [size]="16" />
              {{ i18n.t('topbar.branch') }}
            </span>
          </div>

          <div class="topbar-end">
            @if (auth.currentUser(); as user) {
              <span class="branch-badge">{{ user.email }}</span>
            }
            <span class="status-pill" [class.online]="isOnline()">
              {{ isOnline() ? i18n.t('topbar.online') : i18n.t('topbar.offline') }}
            </span>
            <button type="button" class="btn-lang" (click)="i18n.toggleLanguage()">
              <app-icon name="globe" [size]="16" />
              {{ i18n.t('topbar.language') }}
            </button>
            <button type="button" class="btn-lang" (click)="auth.logout()">
              <app-icon name="logout" [size]="16" />
              {{ i18n.lang() === 'ar' ? 'خروج' : 'Logout' }}
            </button>
          </div>
        </header>

        <main class="content">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styles: [`
    .shell {
      display: flex;
      height: 100vh;
      overflow: hidden;
      background: #f4f6f9;
      color: #0f172a;
      font-family: system-ui, -apple-system, 'Segoe UI', Roboto, 'Noto Sans Arabic', sans-serif;
    }

    .sidebar {
      width: 260px;
      height: 100vh;
      background: #0f2537;
      color: #e2e8f0;
      display: flex;
      flex-direction: column;
      transition: width 0.2s ease;
      flex-shrink: 0;
      overflow: hidden;
    }

    .sidebar.collapsed {
      width: 72px;
    }

    .brand {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 18px 16px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.08);
      flex-shrink: 0;
    }

    .brand-mark {
      width: 38px;
      height: 38px;
      border-radius: 10px;
      background: linear-gradient(135deg, #0d9488, #10b981);
      color: #ffffff;
      font-weight: 700;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }

    .brand-title {
      font-size: 1.05rem;
      font-weight: 700;
      color: #ffffff;
    }

    .brand-sub {
      font-size: 0.72rem;
      color: #94a3b8;
    }

    .nav-list {
      padding: 12px 8px;
      display: flex;
      flex-direction: column;
      gap: 4px;
      flex: 1;
      overflow-y: auto;
      scrollbar-width: thin;
      scrollbar-color: rgba(255, 255, 255, 0.22) transparent;
    }

    .nav-list::-webkit-scrollbar {
      width: 5px;
    }

    .nav-list::-webkit-scrollbar-track {
      background: transparent;
    }

    .nav-list::-webkit-scrollbar-thumb {
      background: rgba(255, 255, 255, 0.22);
      border-radius: 999px;
    }

    .nav-list::-webkit-scrollbar-thumb:hover {
      background: rgba(255, 255, 255, 0.38);
    }

    .nav-item {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 10px 12px;
      border-radius: 8px;
      color: #cbd5e1;
      text-decoration: none;
      font-size: 0.9rem;
      transition: background 0.15s ease, color 0.15s ease;
    }

    .nav-item:hover {
      background: rgba(255, 255, 255, 0.08);
      color: #ffffff;
    }

    .nav-item.active {
      background: #0d9488;
      color: #ffffff;
      font-weight: 600;
    }

    .nav-icon {
      width: 22px;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }

    .main-area {
      flex: 1;
      display: flex;
      flex-direction: column;
      min-width: 0;
      height: 100vh;
      overflow-y: auto;
    }

    .topbar {
      position: sticky;
      top: 0;
      z-index: 20;
      height: 60px;
      min-height: 60px;
      background: #ffffff;
      border-bottom: 1px solid #e2e8f0;
      padding: 0 20px;
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .topbar-start,
    .topbar-end {
      display: flex;
      align-items: center;
      gap: 10px;
    }

    .btn-icon,
    .btn-lang {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      border: 1px solid #cbd5e1;
      background: #ffffff;
      color: #0f2537;
      border-radius: 8px;
      padding: 6px 12px;
      cursor: pointer;
      font-size: 0.875rem;
      font-weight: 500;
    }

    .btn-icon:hover,
    .btn-lang:hover {
      background: #f8fafc;
    }

    .branch-badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 0.85rem;
      font-weight: 600;
      color: #0f2537;
      background: #f1f5f9;
      padding: 6px 12px;
      border-radius: 8px;
    }

    .status-pill {
      font-size: 0.78rem;
      font-weight: 600;
      padding: 4px 10px;
      border-radius: 999px;
      background: #fee2e2;
      color: #991b1b;
    }

    .status-pill.online {
      background: #dcfce7;
      color: #166534;
    }

    .content {
      padding: 24px;
      flex: 1;
    }
  `]
})
export class AppShellComponent {
  protected readonly i18n = inject(TranslationService);
  protected readonly auth = inject(AuthService);
  protected readonly sidebarCollapsed = signal(false);
  protected readonly isOnline = signal(navigator.onLine);

  protected readonly navItems: NavItem[] = [
    { labelKey: 'nav.dashboard', route: '/dashboard', icon: 'dashboard' },
    { labelKey: 'nav.pos', route: '/pos', icon: 'pos' },
    { labelKey: 'nav.medicines', route: '/medicines', icon: 'medicines' },
    { labelKey: 'nav.inventory', route: '/inventory', icon: 'inventory' },
    { labelKey: 'nav.purchasing', route: '/purchasing', icon: 'purchasing' },
    { labelKey: 'nav.sales', route: '/sales', icon: 'sales' },
    { labelKey: 'nav.cash', route: '/cash', icon: 'cash' },
    { labelKey: 'nav.accounting', route: '/accounting', icon: 'accounting' },
    { labelKey: 'nav.reports', route: '/reports', icon: 'reports' },
    { labelKey: 'nav.settings', route: '/settings', icon: 'settings' }
  ];

  constructor() {
    window.addEventListener('online', () => this.isOnline.set(true));
    window.addEventListener('offline', () => this.isOnline.set(false));
  }

  protected toggleSidebar(): void {
    this.sidebarCollapsed.update(v => !v);
  }
}
