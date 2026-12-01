import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';
import { AppIconComponent } from '../../shared/ui/icon.component';

interface SaleRow {
  id: string;
  invoiceNumber: string;
  branchId: string;
  status: number;
  grandTotal: number;
  totalCost: number;
  soldAtUtc: string;
}

@Component({
  selector: 'app-sales',
  standalone: true,
  imports: [RouterLink, AppIconComponent],
  template: `
    <div class="page-card">
      <div class="page-header">
        <h2>{{ i18n.t('nav.sales') }}</h2>
        <a routerLink="/pos" class="btn-primary">
          <app-icon name="pos" [size]="16" />
          {{ i18n.lang() === 'ar' ? 'فاتورة بيع جديدة' : 'New POS Sale' }}
        </a>
      </div>

      <table class="data-table">
        <thead>
          <tr>
            <th>{{ i18n.lang() === 'ar' ? 'رقم الفاتورة' : 'Invoice #' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'التاريخ' : 'Date' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'الإجمالي' : 'Grand Total' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'التكلفة (COGS)' : 'Cost' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'الربح' : 'Profit' }}</th>
            <th>{{ i18n.lang() === 'ar' ? 'الحالة' : 'Status' }}</th>
          </tr>
        </thead>
        <tbody>
          @for (s of sales(); track s.id) {
            <tr>
              <td><strong>{{ s.invoiceNumber }}</strong></td>
              <td>{{ s.soldAtUtc.slice(0, 16).replace('T', ' ') }}</td>
              <td>\${{ s.grandTotal.toFixed(2) }}</td>
              <td>\${{ s.totalCost.toFixed(2) }}</td>
              <td class="profit">\${{ (s.grandTotal - s.totalCost).toFixed(2) }}</td>
              <td>
                <span class="badge">{{ statusLabel(s.status) }}</span>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="empty">{{ i18n.lang() === 'ar' ? 'لا توجد فواتير مبيعات بعد' : 'No sales invoices yet' }}</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .page-header h2 { margin: 0; color: #0f2537; }
    .btn-primary { display: inline-flex; align-items: center; gap: 6px; background: #0d9488; color: #fff; text-decoration: none; border-radius: 8px; padding: 8px 16px; font-weight: 600; font-size: 0.9rem; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    .data-table th, .data-table td { padding: 10px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .profit { color: #15803d; font-weight: 600; }
    .badge { background: #dcfce7; color: #166534; padding: 2px 10px; border-radius: 999px; font-size: 0.78rem; font-weight: 600; }
    .empty { text-align: center !important; color: #94a3b8; padding: 24px !important; }
  `]
})
export class SalesComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected readonly sales = signal<SaleRow[]>([]);

  ngOnInit(): void {
    this.http.get<{ items: SaleRow[] }>(`${API_BASE_URL}/api/v1/pos/sales?pageSize=50`).subscribe({
      next: res => this.sales.set(res.items)
    });
  }

  protected statusLabel(status: number): string {
    const ar = this.i18n.lang() === 'ar';
    switch (status) {
      case 1: return ar ? 'معلقة' : 'Held';
      case 2: return ar ? 'مكتملة' : 'Completed';
      case 3: return ar ? 'مرتجع جزئي' : 'Partially Returned';
      case 4: return ar ? 'مرتجع كلي' : 'Returned';
      default: return ar ? 'ملغاة' : 'Cancelled';
    }
  }
}

