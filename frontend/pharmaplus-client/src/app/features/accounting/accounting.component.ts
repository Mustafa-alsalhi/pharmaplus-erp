import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface TrialBalanceRow {
  accountCode: string;
  nameEn: string;
  nameAr: string;
  totalDebit: number;
  totalCredit: number;
  netBalance: number;
}

interface TrialBalanceResponse {
  rows: TrialBalanceRow[];
  totalDebits: number;
  totalCredits: number;
  isBalanced: boolean;
}

interface BalanceSheetResponse {
  totalAssets: number;
  totalLiabilities: number;
  totalEquity: number;
  reconciles: boolean;
}

@Component({
  selector: 'app-accounting',
  standalone: true,
  template: `
    <div class="acc-grid">
      <div class="page-card">
        <div class="page-header">
          <h2>{{ i18n.lang() === 'ar' ? 'ميزان المراجعة (القيد المزدوج)' : 'Trial Balance (Double-Entry)' }}</h2>
          @if (trialBalance(); as tb) {
            <span class="badge" [class.ok]="tb.isBalanced">
              {{ tb.isBalanced ? (i18n.lang() === 'ar' ? 'متوازن ✓' : 'Balanced ✓') : 'Unbalanced' }}
            </span>
          }
        </div>

        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'الرمز' : 'Code' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الحساب' : 'Account' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'مدين' : 'Debit' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'دائن' : 'Credit' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (r of trialBalance()?.rows ?? []; track r.accountCode) {
              <tr>
                <td><code>{{ r.accountCode }}</code></td>
                <td>{{ i18n.lang() === 'ar' ? r.nameAr : r.nameEn }}</td>
                <td>\${{ r.totalDebit.toFixed(2) }}</td>
                <td>\${{ r.totalCredit.toFixed(2) }}</td>
              </tr>
            }
          </tbody>
          @if (trialBalance(); as tb) {
            <tfoot>
              <tr>
                <th colspan="2">{{ i18n.lang() === 'ar' ? 'الإجمالي' : 'Totals' }}</th>
                <th>\${{ tb.totalDebits.toFixed(2) }}</th>
                <th>\${{ tb.totalCredits.toFixed(2) }}</th>
              </tr>
            </tfoot>
          }
        </table>
      </div>

      <div class="page-card">
        <div class="page-header">
          <h2>{{ i18n.lang() === 'ar' ? 'الميزانية العمومية' : 'Balance Sheet' }}</h2>
          @if (balanceSheet(); as bs) {
            <span class="badge" [class.ok]="bs.reconciles">
              {{ bs.reconciles ? (i18n.lang() === 'ar' ? 'مطابقة ✓' : 'Reconciles ✓') : 'Mismatch' }}
            </span>
          }
        </div>
        @if (balanceSheet(); as bs) {
          <div class="bs-row">
            <span>{{ i18n.lang() === 'ar' ? 'إجمالي الأصول' : 'Total Assets' }}</span>
            <strong>\${{ bs.totalAssets.toFixed(2) }}</strong>
          </div>
          <div class="bs-row">
            <span>{{ i18n.lang() === 'ar' ? 'إجمالي الالتزامات' : 'Total Liabilities' }}</span>
            <strong>\${{ bs.totalLiabilities.toFixed(2) }}</strong>
          </div>
          <div class="bs-row">
            <span>{{ i18n.lang() === 'ar' ? 'حقوق الملكية والأرباح' : 'Total Equity & Earnings' }}</span>
            <strong>\${{ bs.totalEquity.toFixed(2) }}</strong>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .acc-grid { display: grid; grid-template-columns: 2fr 1fr; gap: 16px; }
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .page-header h2 { margin: 0; font-size: 1.1rem; color: #0f2537; }
    .badge { padding: 4px 10px; border-radius: 999px; font-size: 0.78rem; font-weight: 700; background: #fee2e2; color: #991b1b; }
    .badge.ok { background: #dcfce7; color: #166534; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.88rem; }
    .data-table th, .data-table td { padding: 9px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .bs-row { display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #f1f5f9; font-size: 0.95rem; }
  `]
})
export class AccountingComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected readonly trialBalance = signal<TrialBalanceResponse | null>(null);
  protected readonly balanceSheet = signal<BalanceSheetResponse | null>(null);

  ngOnInit(): void {
    this.http.get<TrialBalanceResponse>(`${API_BASE_URL}/api/v1/accounting/trial-balance`).subscribe({
      next: tb => this.trialBalance.set(tb)
    });
    this.http.get<BalanceSheetResponse>(`${API_BASE_URL}/api/v1/accounting/balance-sheet`).subscribe({
      next: bs => this.balanceSheet.set(bs)
    });
  }
}
