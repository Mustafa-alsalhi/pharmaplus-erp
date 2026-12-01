import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface BranchRow {
  id: string;
  code: string;
  nameEn: string;
  nameAr: string;
  isMainBranch: boolean;
  isActive: boolean;
}

interface UserRow {
  id: string;
  email: string;
  fullNameEn: string;
  fullNameAr: string;
  isActive: boolean;
}

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="settings-grid">
      <div class="page-card">
        <div class="card-head">
          <h2>{{ i18n.lang() === 'ar' ? 'الفروع' : 'Branches' }}</h2>
          <button type="button" class="btn-primary" (click)="showBranchForm.set(!showBranchForm())">
            + {{ i18n.lang() === 'ar' ? 'إضافة فرع' : 'Add Branch' }}
          </button>
        </div>

        @if (showBranchForm()) {
          <form (ngSubmit)="createBranch()" class="mini-form">
            <input type="text" [(ngModel)]="bCode" name="bCode" placeholder="BR03" required />
            <input type="text" [(ngModel)]="bNameAr" name="bNameAr" [placeholder]="i18n.lang() === 'ar' ? 'اسم الفرع بالعربية' : 'Branch Arabic Name'" required />
            <input type="text" [(ngModel)]="bNameEn" name="bNameEn" [placeholder]="i18n.lang() === 'ar' ? 'اسم الفرع بالإنجليزية' : 'Branch English Name'" required />
            <button type="submit" class="btn-save">{{ i18n.lang() === 'ar' ? 'حفظ' : 'Save' }}</button>
          </form>
        }

        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'الرمز' : 'Code' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'اسم الفرع' : 'Branch Name' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'النوع' : 'Type' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (b of branches(); track b.id) {
              <tr>
                <td><code>{{ b.code }}</code></td>
                <td>{{ i18n.lang() === 'ar' ? b.nameAr : b.nameEn }}</td>
                <td>{{ b.isMainBranch ? (i18n.lang() === 'ar' ? 'رئيسي' : 'Main') : (i18n.lang() === 'ar' ? 'فرعي' : 'Branch') }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>

      <div class="page-card">
        <div class="card-head">
          <h2>{{ i18n.lang() === 'ar' ? 'المستخدمون' : 'Users' }}</h2>
        </div>
        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'الاسم' : 'Name' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'البريد الإلكتروني' : 'Email' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الحالة' : 'Status' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (u of users(); track u.id) {
              <tr>
                <td>{{ i18n.lang() === 'ar' ? u.fullNameAr : u.fullNameEn }}</td>
                <td>{{ u.email }}</td>
                <td><span class="badge">{{ u.isActive ? (i18n.lang() === 'ar' ? 'نشط' : 'Active') : 'Inactive' }}</span></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .settings-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(360px, 1fr)); gap: 16px; }
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .card-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; }
    .card-head h2 { margin: 0; font-size: 1.1rem; color: #0f2537; }
    .btn-primary { background: #0d9488; color: #fff; border: none; border-radius: 8px; padding: 7px 14px; cursor: pointer; font-weight: 600; font-size: 0.85rem; }
    .mini-form { display: flex; flex-wrap: wrap; gap: 8px; padding: 12px; background: #f8fafc; border-radius: 8px; margin-bottom: 14px; }
    .mini-form input { padding: 7px 10px; border: 1px solid #cbd5e1; border-radius: 8px; }
    .btn-save { background: #0f2537; color: #fff; border: none; border-radius: 8px; padding: 7px 14px; cursor: pointer; font-weight: 600; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.88rem; }
    .data-table th, .data-table td { padding: 9px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .badge { background: #dcfce7; color: #166534; padding: 2px 8px; border-radius: 999px; font-size: 0.78rem; font-weight: 600; }
  `]
})
export class SettingsComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected readonly branches = signal<BranchRow[]>([]);
  protected readonly users = signal<UserRow[]>([]);
  protected readonly showBranchForm = signal(false);
  protected bCode = '';
  protected bNameAr = '';
  protected bNameEn = '';

  ngOnInit(): void {
    this.loadAll();
  }

  protected loadAll(): void {
    this.http.get<BranchRow[]>(`${API_BASE_URL}/api/v1/branches`).subscribe({
      next: list => this.branches.set(list)
    });
    this.http.get<{ items: UserRow[] }>(`${API_BASE_URL}/api/v1/users?pageSize=50`).subscribe({
      next: res => this.users.set(res.items)
    });
  }

  protected createBranch(): void {
    if (!this.bCode.trim() || !this.bNameAr.trim() || !this.bNameEn.trim()) return;
    this.http.post(`${API_BASE_URL}/api/v1/branches`, {
      code: this.bCode,
      nameEn: this.bNameEn,
      nameAr: this.bNameAr
    }).subscribe({
      next: () => {
        this.bCode = '';
        this.bNameAr = '';
        this.bNameEn = '';
        this.showBranchForm.set(false);
        this.loadAll();
      }
    });
  }
}
