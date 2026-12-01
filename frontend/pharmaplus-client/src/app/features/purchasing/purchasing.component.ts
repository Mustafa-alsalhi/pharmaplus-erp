import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface SupplierDto {
  id: string;
  code: string;
  nameEn: string;
  nameAr: string;
  phone: string | null;
  currentBalance: number;
  isActive: boolean;
}

@Component({
  selector: 'app-purchasing',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="page-stack">
      <div class="page-card">
        <div class="page-header">
          <h2>{{ i18n.t('nav.purchasing') }}</h2>
          <button type="button" class="btn-primary" (click)="showForm.set(!showForm())">
            + {{ i18n.lang() === 'ar' ? 'إضافة مورد جديد' : 'Add Supplier' }}
          </button>
        </div>

        @if (showForm()) {
          <form (ngSubmit)="createSupplier()" class="inline-form">
            <input type="text" [(ngModel)]="code" name="code" placeholder="SUP-03" required />
            <input type="text" [(ngModel)]="nameAr" name="nameAr" [placeholder]="i18n.lang() === 'ar' ? 'الاسم بالعربية' : 'Arabic Name'" required />
            <input type="text" [(ngModel)]="nameEn" name="nameEn" [placeholder]="i18n.lang() === 'ar' ? 'الاسم بالإنجليزية' : 'English Name'" required />
            <input type="text" [(ngModel)]="phone" name="phone" [placeholder]="i18n.lang() === 'ar' ? 'الهاتف' : 'Phone'" />
            <button type="submit" class="btn-save">{{ i18n.lang() === 'ar' ? 'حفظ' : 'Save' }}</button>
          </form>
        }

        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'الرمز' : 'Code' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'المورد' : 'Supplier' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الهاتف' : 'Phone' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الرصيد المستحق' : 'Balance Due' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الحالة' : 'Status' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (s of suppliers(); track s.id) {
              <tr>
                <td><code>{{ s.code }}</code></td>
                <td>{{ i18n.lang() === 'ar' ? s.nameAr : s.nameEn }}</td>
                <td>{{ s.phone ?? '-' }}</td>
                <td><strong>\${{ s.currentBalance.toFixed(2) }}</strong></td>
                <td>
                  <span class="badge" [class.ok]="s.isActive">
                    {{ s.isActive ? (i18n.lang() === 'ar' ? 'نشط' : 'Active') : (i18n.lang() === 'ar' ? 'متوقف' : 'Inactive') }}
                  </span>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">{{ i18n.lang() === 'ar' ? 'لا يوجد موردون' : 'No suppliers found' }}</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .page-stack { display: flex; flex-direction: column; gap: 16px; }
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .page-header h2 { margin: 0; color: #0f2537; }
    .btn-primary { background: #0d9488; color: #fff; border: none; border-radius: 8px; padding: 8px 16px; cursor: pointer; font-weight: 600; }
    .inline-form { display: flex; flex-wrap: wrap; gap: 10px; margin-bottom: 16px; padding: 14px; background: #f8fafc; border-radius: 8px; }
    .inline-form input { padding: 8px 12px; border: 1px solid #cbd5e1; border-radius: 8px; }
    .btn-save { background: #0f2537; color: #fff; border: none; border-radius: 8px; padding: 8px 18px; cursor: pointer; font-weight: 600; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    .data-table th, .data-table td { padding: 10px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .badge { padding: 2px 10px; border-radius: 999px; font-size: 0.78rem; font-weight: 600; background: #fee2e2; color: #991b1b; }
    .badge.ok { background: #dcfce7; color: #166534; }
    .empty { text-align: center !important; color: #94a3b8; padding: 24px !important; }
  `]
})
export class PurchasingComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);

  protected readonly suppliers = signal<SupplierDto[]>([]);
  protected readonly showForm = signal(false);
  protected code = '';
  protected nameAr = '';
  protected nameEn = '';
  protected phone = '';

  ngOnInit(): void {
    this.loadSuppliers();
  }

  protected loadSuppliers(): void {
    this.http.get<SupplierDto[]>(`${API_BASE_URL}/api/v1/purchasing/suppliers`).subscribe({
      next: list => this.suppliers.set(list)
    });
  }

  protected createSupplier(): void {
    if (!this.code.trim() || !this.nameAr.trim() || !this.nameEn.trim()) return;
    this.http.post(`${API_BASE_URL}/api/v1/purchasing/suppliers`, {
      code: this.code,
      nameEn: this.nameEn,
      nameAr: this.nameAr,
      phone: this.phone || null
    }).subscribe({
      next: () => {
        this.code = '';
        this.nameAr = '';
        this.nameEn = '';
        this.phone = '';
        this.showForm.set(false);
        this.loadSuppliers();
      }
    });
  }
}

