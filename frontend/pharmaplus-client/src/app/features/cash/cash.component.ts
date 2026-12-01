import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

@Component({
  selector: 'app-cash',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="page-card">
      <h2>{{ i18n.t('nav.cash') }}</h2>
      <p class="sub">{{ i18n.lang() === 'ar' ? 'إدارة الصناديق النقدية وفتح/إغلاق الورديات والمصروفات التشغيلية.' : 'Manage cash registers, open/close shifts, and operating expenses.' }}</p>

      @if (message()) {
        <div class="notice">{{ message() }}</div>
      }

      <div class="cards-row">
        <div class="mini-card">
          <h3>{{ i18n.lang() === 'ar' ? 'إنشاء صندوق نقدي جديد' : 'Create Cash Register' }}</h3>
          <div class="form-col">
            <input type="text" [(ngModel)]="regCode" placeholder="POS-02" />
            <input type="text" [(ngModel)]="regNameAr" [placeholder]="i18n.lang() === 'ar' ? 'اسم الصندوق بالعربية' : 'Register Arabic Name'" />
            <input type="text" [(ngModel)]="regNameEn" [placeholder]="i18n.lang() === 'ar' ? 'اسم الصندوق بالإنجليزية' : 'Register English Name'" />
            <button type="button" class="btn-primary" (click)="createRegister()">
              {{ i18n.lang() === 'ar' ? 'إنشاء الصندوق' : 'Create Register' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-card h2 { margin: 0 0 6px; color: #0f2537; }
    .sub { color: #64748b; margin: 0 0 16px; }
    .notice { background: #dcfce7; color: #166534; padding: 10px 14px; border-radius: 8px; margin-bottom: 16px; font-weight: 600; }
    .cards-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 16px; }
    .mini-card { border: 1px solid #e2e8f0; border-radius: 10px; padding: 16px; }
    .mini-card h3 { margin: 0 0 12px; font-size: 1rem; color: #0f2537; }
    .form-col { display: flex; flex-direction: column; gap: 10px; }
    .form-col input { padding: 8px 12px; border: 1px solid #cbd5e1; border-radius: 8px; }
    .btn-primary { background: #0d9488; color: #fff; border: none; border-radius: 8px; padding: 10px; cursor: pointer; font-weight: 600; }
  `]
})
export class CashComponent {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  protected regCode = '';
  protected regNameAr = '';
  protected regNameEn = '';
  protected readonly message = signal<string | null>(null);

  protected createRegister(): void {
    const branchId = this.auth.currentUser()?.branchId;
    if (!branchId || !this.regCode.trim()) return;

    this.http.post<{ code: string }>(`${API_BASE_URL}/api/v1/cash/registers`, {
      branchId,
      code: this.regCode,
      nameEn: this.regNameEn || this.regCode,
      nameAr: this.regNameAr || this.regCode
    }).subscribe({
      next: res => {
        this.message.set(this.i18n.lang() === 'ar' ? `تم إنشاء الصندوق ${res.code} بنجاح.` : `Cash register ${res.code} created.`);
        this.regCode = '';
        this.regNameAr = '';
        this.regNameEn = '';
      }
    });
  }
}

