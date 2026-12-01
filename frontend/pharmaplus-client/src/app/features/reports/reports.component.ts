import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface InventoryValuation {
  grandCostValue: number;
  grandRetailValue: number;
  items: { medicineId: string; totalQuantity: number; totalCostValue: number; totalRetailValue: number }[];
}

interface IncomeStatement {
  totalRevenue: number;
  totalExpenses: number;
  netIncome: number;
}

@Component({
  selector: 'app-reports',
  standalone: true,
  template: `
    <div class="reports-grid">
      <div class="page-card">
        <h2>{{ i18n.lang() === 'ar' ? 'تقرير تقييم المخزون' : 'Inventory Valuation Report' }}</h2>
        @if (valuation(); as v) {
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'التكلفة الإجمالية للمخزون' : 'Total Cost Value' }}</span>
            <strong>\${{ v.grandCostValue.toFixed(2) }}</strong>
          </div>
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'القيمة البيعية المتوقعة' : 'Total Retail Value' }}</span>
            <strong>\${{ v.grandRetailValue.toFixed(2) }}</strong>
          </div>
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'الهامش المتوقع' : 'Expected Margin' }}</span>
            <strong class="green">\${{ (v.grandRetailValue - v.grandCostValue).toFixed(2) }}</strong>
          </div>
        }
      </div>

      <div class="page-card">
        <h2>{{ i18n.lang() === 'ar' ? 'قائمة الدخل (الأرباح والخسائر)' : 'Income Statement (P&L)' }}</h2>
        @if (income(); as inc) {
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'إجمالي الإيرادات' : 'Total Revenue' }}</span>
            <strong>\${{ inc.totalRevenue.toFixed(2) }}</strong>
          </div>
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'إجمالي المصروفات والتكاليف' : 'Total Expenses & COGS' }}</span>
            <strong>\${{ inc.totalExpenses.toFixed(2) }}</strong>
          </div>
          <div class="metric-row">
            <span>{{ i18n.lang() === 'ar' ? 'صافي الربح' : 'Net Income' }}</span>
            <strong class="green">\${{ inc.netIncome.toFixed(2) }}</strong>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .reports-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(340px, 1fr)); gap: 16px; }
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-card h2 { margin: 0 0 16px; font-size: 1.1rem; color: #0f2537; }
    .metric-row { display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #f1f5f9; }
    .green { color: #15803d; }
  `]
})
export class ReportsComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected readonly valuation = signal<InventoryValuation | null>(null);
  protected readonly income = signal<IncomeStatement | null>(null);

  ngOnInit(): void {
    this.http.get<InventoryValuation>(`${API_BASE_URL}/api/v1/reports/inventory-valuation`).subscribe({
      next: res => this.valuation.set(res)
    });
    this.http.get<IncomeStatement>(`${API_BASE_URL}/api/v1/accounting/income-statement`).subscribe({
      next: res => this.income.set(res)
    });
  }
}

