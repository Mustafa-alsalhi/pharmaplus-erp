import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface MedicineItem {
  id: string;
  sku: string;
  arabicName: string;
  englishName: string;
  genericName: string | null;
  primaryBarcode: string | null;
  sellingPrice: number;
  purchasePrice: number;
  requiresPrescription: boolean;
  isActive: boolean;
}

interface LookupOption {
  id: string;
  code: string;
  nameEn: string;
  nameAr: string;
}

@Component({
  selector: 'app-medicines',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="page-card">
      <div class="page-header">
        <h2>{{ i18n.t('nav.medicines') }}</h2>
        <div class="search-controls">
          <input
            type="text"
            [(ngModel)]="query"
            (keyup.enter)="loadMedicines()"
            [placeholder]="i18n.lang() === 'ar' ? 'ابحث بالاسم أو الباركود أو SKU...' : 'Search by name, barcode, or SKU...'"
          />
          <button type="button" class="btn-outline" (click)="loadMedicines()">
            {{ i18n.lang() === 'ar' ? 'بحث' : 'Search' }}
          </button>
          <button type="button" class="btn-primary" (click)="showAddForm.set(!showAddForm())">
            + {{ i18n.lang() === 'ar' ? 'إضافة دواء' : 'Add Medicine' }}
          </button>
        </div>
      </div>

      @if (feedback()) {
        <div class="notice" [class.error]="isError()">{{ feedback() }}</div>
      }

      @if (showAddForm()) {
        <form (ngSubmit)="createMedicine()" class="create-form">
          <input type="text" [(ngModel)]="newMed.sku" name="sku" placeholder="SKU (e.g. MED-100)" required />
          <input type="text" [(ngModel)]="newMed.arabicName" name="arabicName" [placeholder]="i18n.lang() === 'ar' ? 'الاسم بالعربية' : 'Arabic Name'" required />
          <input type="text" [(ngModel)]="newMed.englishName" name="englishName" [placeholder]="i18n.lang() === 'ar' ? 'الاسم بالإنجليزية' : 'English Name'" required />
          <input type="text" [(ngModel)]="newMed.primaryBarcode" name="barcode" [placeholder]="i18n.lang() === 'ar' ? 'الباركود' : 'Barcode'" />
          <select [(ngModel)]="newMed.categoryId" name="categoryId" required>
            @for (c of categories(); track c.id) {
              <option [value]="c.id">{{ i18n.lang() === 'ar' ? c.nameAr : c.nameEn }}</option>
            }
          </select>
          <select [(ngModel)]="newMed.baseUnitId" name="baseUnitId" required>
            @for (u of units(); track u.id) {
              <option [value]="u.id">{{ i18n.lang() === 'ar' ? u.nameAr : u.nameEn }}</option>
            }
          </select>
          <input type="number" step="0.01" [(ngModel)]="newMed.purchasePrice" name="purchasePrice" [placeholder]="i18n.lang() === 'ar' ? 'سعر الشراء' : 'Purchase Price'" required />
          <input type="number" step="0.01" [(ngModel)]="newMed.sellingPrice" name="sellingPrice" [placeholder]="i18n.lang() === 'ar' ? 'سعر البيع' : 'Selling Price'" required />
          <label class="rx-check">
            <input type="checkbox" [(ngModel)]="newMed.requiresPrescription" name="rx" />
            {{ i18n.lang() === 'ar' ? 'يتطلب وصفة (Rx)' : 'Requires Rx' }}
          </label>
          <button type="submit" class="btn-save">{{ i18n.lang() === 'ar' ? 'حفظ الدواء' : 'Save Medicine' }}</button>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>SKU</th>
            <th>{{ i18n.lang() === 'ar' ? 'الاسم العربي' : 'Arabic Name' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'الاسم الإنجليزي' : 'English Name' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'الباركود' : 'Barcode' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'سعر الشراء' : 'Cost' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'سعر البيع' : 'Price' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'وصفة' : 'Rx' }}</th>
          </tr>
        </thead>
        <tbody>
          @for (m of items(); track m.id) {
            <tr>
              <td><code>{{ m.sku }}</code></td>
              <td>{{ m.arabicName }}</td>
              <td>{{ m.englishName }}</td>
              <td><code>{{ m.primaryBarcode ?? '-' }}</code></td>
              <td>\${{ m.purchasePrice.toFixed(2) }}</td>
              <td><strong>\${{ m.sellingPrice.toFixed(2) }}</strong></td>
              <td>
                @if (m.requiresPrescription) {
                  <span class="badge-rx">Rx</span>
                } @else {
                  <span class="badge-otc">OTC</span>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="empty">{{ i18n.lang() === 'ar' ? 'لا توجد أدوية' : 'No medicines found' }}</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; margin-bottom: 16px; }
    .page-header h2 { margin: 0; color: #0f2537; }
    .search-controls { display: flex; gap: 8px; flex-wrap: wrap; }
    .search-controls input { padding: 8px 12px; border: 1px solid #cbd5e1; border-radius: 8px; min-width: 240px; }
    .btn-primary { background: #0d9488; color: #fff; border: none; border-radius: 8px; padding: 8px 16px; cursor: pointer; font-weight: 600; }
    .btn-outline { background: #fff; color: #0f2537; border: 1px solid #cbd5e1; border-radius: 8px; padding: 8px 14px; cursor: pointer; font-weight: 600; }
    .notice { padding: 10px 14px; border-radius: 8px; background: #dcfce7; color: #166534; margin-bottom: 14px; font-weight: 600; }
    .notice.error { background: #fee2e2; color: #991b1b; }
    .create-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 10px; padding: 16px; background: #f8fafc; border-radius: 10px; margin-bottom: 16px; border: 1px solid #e2e8f0; }
    .create-form input, .create-form select { padding: 8px 10px; border: 1px solid #cbd5e1; border-radius: 8px; }
    .rx-check { display: flex; align-items: center; gap: 6px; font-size: 0.88rem; }
    .btn-save { background: #0f2537; color: #fff; border: none; border-radius: 8px; padding: 9px 16px; cursor: pointer; font-weight: 600; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    .data-table th, .data-table td { padding: 10px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .badge-rx { background: #fee2e2; color: #991b1b; padding: 2px 8px; border-radius: 999px; font-size: 0.75rem; font-weight: 700; }
    .badge-otc { background: #dcfce7; color: #166534; padding: 2px 8px; border-radius: 999px; font-size: 0.75rem; font-weight: 700; }
    .empty { text-align: center !important; color: #94a3b8; padding: 24px !important; }
  `]
})
export class MedicinesComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected query = '';
  protected readonly items = signal<MedicineItem[]>([]);
  protected readonly categories = signal<LookupOption[]>([]);
  protected readonly units = signal<LookupOption[]>([]);
  protected readonly showAddForm = signal(false);
  protected readonly feedback = signal<string | null>(null);
  protected readonly isError = signal(false);

  protected newMed = {
    sku: '',
    arabicName: '',
    englishName: '',
    primaryBarcode: '',
    categoryId: '',
    baseUnitId: '',
    purchasePrice: 0,
    sellingPrice: 0,
    requiresPrescription: false
  };

  ngOnInit(): void {
    this.loadMedicines();
    this.http.get<LookupOption[]>(`${API_BASE_URL}/api/v1/medicine-categories`).subscribe({
      next: cats => {
        this.categories.set(cats);
        if (cats.length > 0) this.newMed.categoryId = cats[0].id;
      }
    });
    this.http.get<LookupOption[]>(`${API_BASE_URL}/api/v1/units`).subscribe({
      next: u => {
        this.units.set(u);
        if (u.length > 0) this.newMed.baseUnitId = u[0].id;
      }
    });
  }

  protected loadMedicines(): void {
    const q = this.query.trim();
    const url = q
      ? `${API_BASE_URL}/api/v1/medicines?q=${encodeURIComponent(q)}&pageSize=50`
      : `${API_BASE_URL}/api/v1/medicines?pageSize=50`;

    this.http.get<{ items: MedicineItem[] }>(url).subscribe({
      next: res => this.items.set(res.items)
    });
  }

  protected createMedicine(): void {
    if (!this.newMed.sku.trim() || !this.newMed.arabicName.trim() || !this.newMed.englishName.trim()) return;
    this.feedback.set(null);

    this.http.post(`${API_BASE_URL}/api/v1/medicines`, this.newMed).subscribe({
      next: () => {
        this.isError.set(false);
        this.feedback.set(this.i18n.lang() === 'ar' ? 'تمت إضافة الدواء بنجاح.' : 'Medicine created successfully.');
        this.showAddForm.set(false);
        this.newMed.sku = '';
        this.newMed.arabicName = '';
        this.newMed.englishName = '';
        this.newMed.primaryBarcode = '';
        this.loadMedicines();
      },
      error: err => {
        this.isError.set(true);
        this.feedback.set(err?.error?.message ?? 'Failed to create medicine.');
      }
    });
  }
}
