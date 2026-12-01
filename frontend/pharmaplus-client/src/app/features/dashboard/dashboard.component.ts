import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';
import { AppIconComponent } from '../../shared/ui/icon.component';

interface SalesTrendPoint {
  date: string;
  revenue: number;
  grossProfit: number;
  count: number;
}

interface CategorySlice {
  categoryEn: string;
  categoryAr: string;
  value: number;
  quantity: number;
}

interface RecentInvoice {
  id: string;
  invoiceNumber: string;
  grandTotal: number;
  status: number;
  soldAtUtc: string;
}

interface ExpiryAlert {
  id: string;
  batchNumber: string;
  expiryDate: string;
  availableQuantity: number;
  medicineEn: string;
  medicineAr: string;
}

interface DashboardSummary {
  todaySalesTotal: number;
  todayGrossProfit: number;
  todayInvoicesCount: number;
  currentInventoryValue: number;
  expiredInventoryValue: number;
  supplierPayablesTotal: number;
  activeBranchesCount: number;
  activeMedicinesCount: number;
  nearExpiryCount: number;
  lowStockCount: number;
  salesTrend: SalesTrendPoint[];
  categoryBreakdown: CategorySlice[];
  recentInvoices: RecentInvoice[];
  expiryAlerts: ExpiryAlert[];
}

const CHART_PALETTE = ['#0f2537', '#0d9488', '#10b981', '#f59e0b', '#6366f1', '#ec4899'];

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, AppIconComponent],
  template: `
    <div class="dash-page">
      <div class="dash-header">
        <div>
          <h1>{{ i18n.lang() === 'ar' ? 'لوحة تحكم الإدارة التنفيذية' : 'Executive Manager Dashboard' }}</h1>
          <p class="subtitle">{{ i18n.t('dashboard.description') }}</p>
        </div>
        <div class="header-actions">
          <a routerLink="/pos" class="btn-primary">
            <app-icon name="pos" [size]="16" />
            {{ i18n.lang() === 'ar' ? 'فتح نقطة البيع' : 'Open POS' }}
          </a>
          <button type="button" class="btn-outline" (click)="loadSummary()" [disabled]="loading()">
            <app-icon name="refresh" [size]="16" />
            {{ i18n.lang() === 'ar' ? 'تحديث' : 'Refresh' }}
          </button>
        </div>
      </div>

      @if (errorMsg()) {
        <div class="alert-error">{{ errorMsg() }}</div>
      }

      <!-- KPI Grid -->
      <div class="kpi-grid">
        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'مبيعات اليوم' : "Today's Sales" }}</span>
            <span class="kpi-icon teal"><app-icon name="dollar" [size]="18" /></span>
          </div>
          <div class="kpi-value">\${{ (summary()?.todaySalesTotal ?? 0).toFixed(2) }}</div>
          <div class="kpi-sub">{{ summary()?.todayInvoicesCount ?? 0 }} {{ i18n.lang() === 'ar' ? 'فاتورة اليوم' : 'invoices today' }}</div>
        </div>

        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'مجمل الربح اليوم' : 'Today Gross Profit' }}</span>
            <span class="kpi-icon green"><app-icon name="reports" [size]="18" /></span>
          </div>
          <div class="kpi-value green-text">\${{ (summary()?.todayGrossProfit ?? 0).toFixed(2) }}</div>
          <div class="kpi-sub">{{ i18n.lang() === 'ar' ? 'بعد خصم تكلفة البضاعة' : 'Net of COGS' }}</div>
        </div>

        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'قيمة المخزون السليم' : 'Active Inventory Value' }}</span>
            <span class="kpi-icon navy"><app-icon name="inventory" [size]="18" /></span>
          </div>
          <div class="kpi-value">\${{ (summary()?.currentInventoryValue ?? 0).toFixed(2) }}</div>
          <div class="kpi-sub">{{ summary()?.activeMedicinesCount ?? 0 }} {{ i18n.lang() === 'ar' ? 'صنف نشط' : 'active medicines' }}</div>
        </div>

        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'ذمم الموردين' : 'Supplier Payables' }}</span>
            <span class="kpi-icon amber"><app-icon name="purchasing" [size]="18" /></span>
          </div>
          <div class="kpi-value">\${{ (summary()?.supplierPayablesTotal ?? 0).toFixed(2) }}</div>
          <div class="kpi-sub">{{ summary()?.activeBranchesCount ?? 0 }} {{ i18n.lang() === 'ar' ? 'فروع نشطة' : 'active branches' }}</div>
        </div>

        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'تنبيهات قرب الانتهاء' : 'Near-Expiry Alerts' }}</span>
            <span class="kpi-icon red"><app-icon name="clock" [size]="18" /></span>
          </div>
          <div class="kpi-value" [class.warn-text]="(summary()?.nearExpiryCount ?? 0) > 0">
            {{ summary()?.nearExpiryCount ?? 0 }}
          </div>
          <div class="kpi-sub">{{ i18n.lang() === 'ar' ? 'خلال 90 يوماً' : 'Within 90 days' }}</div>
        </div>

        <div class="kpi-card">
          <div class="kpi-top">
            <span class="kpi-label">{{ i18n.lang() === 'ar' ? 'أصناف تحت حد الطلب' : 'Low Stock Alerts' }}</span>
            <span class="kpi-icon red"><app-icon name="alert" [size]="18" /></span>
          </div>
          <div class="kpi-value" [class.warn-text]="(summary()?.lowStockCount ?? 0) > 0">
            {{ summary()?.lowStockCount ?? 0 }}
          </div>
          <div class="kpi-sub">{{ i18n.lang() === 'ar' ? 'تحتاج إعادة طلب' : 'Reorder required' }}</div>
        </div>
      </div>

      <!-- Charts Row -->
      <div class="charts-grid">
        <!-- 7-Day Sales & Profit Bar Chart -->
        <div class="panel">
          <div class="panel-header">
            <h3>{{ i18n.lang() === 'ar' ? 'اتجاه المبيعات والأرباح (آخر 7 أيام)' : '7-Day Sales & Gross Profit Trend' }}</h3>
            <div class="legend-inline">
              <span><i class="dot navy-bg"></i> {{ i18n.lang() === 'ar' ? 'المبيعات' : 'Revenue' }}</span>
              <span><i class="dot teal-bg"></i> {{ i18n.lang() === 'ar' ? 'الربح' : 'Profit' }}</span>
            </div>
          </div>

          <div class="chart-wrapper">
            <svg viewBox="0 0 560 220" class="bar-svg" preserveAspectRatio="none">
              <line x1="40" y1="20" x2="540" y2="20" class="grid-line" />
              <line x1="40" y1="75" x2="540" y2="75" class="grid-line" />
              <line x1="40" y1="130" x2="540" y2="130" class="grid-line" />
              <line x1="40" y1="185" x2="540" y2="185" class="axis-line" />

              @for (bar of barChartData(); track bar.date; let idx = $index) {
                <g [attr.transform]="'translate(' + (55 + idx * 70) + ', 0)'">
                  <rect
                    x="0"
                    [attr.y]="185 - bar.revHeight"
                    width="22"
                    [attr.height]="bar.revHeight"
                    rx="4"
                    fill="#0f2537">
                    <title>{{ bar.date }} Revenue: \${{ bar.revenue.toFixed(2) }}</title>
                  </rect>
                  <rect
                    x="26"
                    [attr.y]="185 - bar.profHeight"
                    width="22"
                    [attr.height]="bar.profHeight"
                    rx="4"
                    fill="#0d9488">
                    <title>{{ bar.date }} Profit: \${{ bar.grossProfit.toFixed(2) }}</title>
                  </rect>
                  <text x="24" y="205" text-anchor="middle" class="axis-label">{{ bar.date }}</text>
                </g>
              }
            </svg>
          </div>
        </div>

        <!-- Inventory Distribution Donut Chart -->
        <div class="panel">
          <div class="panel-header">
            <h3>{{ i18n.lang() === 'ar' ? 'توزيع قيمة المخزون حسب التصنيف' : 'Inventory Value by Category' }}</h3>
          </div>

          <div class="donut-layout">
            <svg viewBox="0 0 180 180" class="donut-svg">
              <circle cx="90" cy="90" r="64" fill="none" stroke="#f1f5f9" stroke-width="24" />
              @for (seg of donutSegments(); track seg.label) {
                <circle
                  cx="90"
                  cy="90"
                  r="64"
                  fill="none"
                  [attr.stroke]="seg.color"
                  stroke-width="24"
                  [attr.stroke-dasharray]="seg.dashArray"
                  [attr.stroke-dashoffset]="seg.dashOffset"
                  transform="rotate(-90 90 90)">
                  <title>{{ seg.label }}: \${{ seg.value.toFixed(2) }} ({{ seg.pct.toFixed(1) }}%)</title>
                </circle>
              }
              <text x="90" y="86" text-anchor="middle" class="donut-total-label">
                {{ i18n.lang() === 'ar' ? 'الإجمالي' : 'Total' }}
              </text>
              <text x="90" y="106" text-anchor="middle" class="donut-total-val">
                \${{ (summary()?.currentInventoryValue ?? 0).toFixed(0) }}
              </text>
            </svg>

            <div class="donut-legend">
              @for (seg of donutSegments(); track seg.label) {
                <div class="legend-row">
                  <span class="legend-name">
                    <i class="dot" [style.background]="seg.color"></i>
                    {{ seg.label }}
                  </span>
                  <span class="legend-val">\${{ seg.value.toFixed(0) }} ({{ seg.pct.toFixed(0) }}%)</span>
                </div>
              } @empty {
                <div class="empty-note">{{ i18n.lang() === 'ar' ? 'لا توجد بيانات مخزون بعد' : 'No inventory data yet' }}</div>
              }
            </div>
          </div>
        </div>
      </div>

      <!-- Operational Tables Row -->
      <div class="tables-grid">
        <div class="panel">
          <div class="panel-header">
            <h3>{{ i18n.lang() === 'ar' ? 'تشغيلات قريبة الانتهاء (FEFO)' : 'Near-Expiry Batches (FEFO Priority)' }}</h3>
            <a routerLink="/inventory" class="link-sm">{{ i18n.lang() === 'ar' ? 'عرض الكل' : 'View All' }}</a>
          </div>
          <table class="data-table">
            <thead>
              <tr>
                <th>{{ i18n.lang() === 'ar' ? 'الدواء' : 'Medicine' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'رقم التشغيلة' : 'Batch #' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'الانتهاء' : 'Expiry' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'الكمية' : 'Qty' }}</th>
              </tr>
            </thead>
            <tbody>
              @for (a of summary()?.expiryAlerts ?? []; track a.id) {
                <tr>
                  <td>{{ i18n.lang() === 'ar' ? a.medicineAr : a.medicineEn }}</td>
                  <td><code>{{ a.batchNumber }}</code></td>
                  <td><span class="badge-amber">{{ a.expiryDate }}</span></td>
                  <td>{{ a.availableQuantity }}</td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="4" class="empty-note">{{ i18n.lang() === 'ar' ? 'لا توجد تشغيلات قريبة الانتهاء' : 'No near-expiry batches' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="panel">
          <div class="panel-header">
            <h3>{{ i18n.lang() === 'ar' ? 'أحدث فواتير المبيعات' : 'Recent Sales Invoices' }}</h3>
            <a routerLink="/pos" class="link-sm">{{ i18n.lang() === 'ar' ? 'فاتورة جديدة' : 'New Sale' }}</a>
          </div>
          <table class="data-table">
            <thead>
              <tr>
                <th>{{ i18n.lang() === 'ar' ? 'رقم الفاتورة' : 'Invoice #' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'التاريخ' : 'Date' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'الإجمالي' : 'Total' }}</th>
              </tr>
            </thead>
            <tbody>
              @for (inv of summary()?.recentInvoices ?? []; track inv.id) {
                <tr>
                  <td><strong>{{ inv.invoiceNumber }}</strong></td>
                  <td>{{ inv.soldAtUtc.slice(0, 16).replace('T', ' ') }}</td>
                  <td>\${{ inv.grandTotal.toFixed(2) }}</td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="3" class="empty-note">{{ i18n.lang() === 'ar' ? 'لا توجد مبيعات مسجلة اليوم بعد' : 'No sales recorded yet' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .dash-page { display: flex; flex-direction: column; gap: 20px; }
    .dash-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
    .dash-header h1 { margin: 0 0 4px; font-size: 1.45rem; color: #0f2537; }
    .subtitle { margin: 0; color: #64748b; font-size: 0.9rem; }
    .header-actions { display: flex; gap: 10px; }
    .btn-primary { display: inline-flex; align-items: center; gap: 6px; background: #0d9488; color: #fff; text-decoration: none; padding: 9px 16px; border-radius: 8px; font-weight: 600; font-size: 0.875rem; }
    .btn-outline { display: inline-flex; align-items: center; gap: 6px; background: #fff; color: #0f2537; border: 1px solid #cbd5e1; padding: 9px 14px; border-radius: 8px; font-weight: 600; cursor: pointer; font-size: 0.875rem; }
    .alert-error { background: #fee2e2; color: #991b1b; padding: 10px 14px; border-radius: 8px; font-size: 0.9rem; }

    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 14px; }
    .kpi-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 16px 18px; display: flex; flex-direction: column; gap: 6px; }
    .kpi-top { display: flex; justify-content: space-between; align-items: center; }
    .kpi-label { font-size: 0.82rem; color: #64748b; font-weight: 600; }
    .kpi-icon { width: 30px; height: 30px; border-radius: 8px; display: flex; align-items: center; justify-content: center; font-size: 0.95rem; }
    .kpi-icon.teal { background: #f0fdfa; color: #0d9488; }
    .kpi-icon.green { background: #dcfce7; color: #15803d; }
    .kpi-icon.navy { background: #e0f2fe; color: #0f2537; }
    .kpi-icon.amber { background: #fef3c7; color: #b45309; }
    .kpi-icon.red { background: #fee2e2; color: #b91c1c; }
    .kpi-value { font-size: 1.5rem; font-weight: 800; color: #0f2537; }
    .kpi-value.green-text { color: #15803d; }
    .kpi-value.warn-text { color: #b91c1c; }
    .kpi-sub { font-size: 0.78rem; color: #94a3b8; }

    .charts-grid, .tables-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(380px, 1fr)); gap: 16px; }
    .panel { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 18px 20px; }
    .panel-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; gap: 10px; }
    .panel-header h3 { margin: 0; font-size: 1rem; color: #0f2537; }
    .link-sm { font-size: 0.82rem; color: #0d9488; text-decoration: none; font-weight: 600; }

    .legend-inline { display: flex; gap: 14px; font-size: 0.8rem; color: #475569; }
    .dot { display: inline-block; width: 10px; height: 10px; border-radius: 50%; margin-inline-end: 5px; }
    .navy-bg { background: #0f2537; }
    .teal-bg { background: #0d9488; }

    .chart-wrapper { width: 100%; height: 220px; }
    .bar-svg { width: 100%; height: 100%; }
    .grid-line { stroke: #f1f5f9; stroke-width: 1; }
    .axis-line { stroke: #cbd5e1; stroke-width: 1.5; }
    .axis-label { font-size: 11px; fill: #64748b; }

    .donut-layout { display: flex; align-items: center; gap: 20px; flex-wrap: wrap; }
    .donut-svg { width: 170px; height: 170px; flex-shrink: 0; }
    .donut-total-label { font-size: 11px; fill: #64748b; }
    .donut-total-val { font-size: 16px; font-weight: 800; fill: #0f2537; }
    .donut-legend { flex: 1; display: flex; flex-direction: column; gap: 8px; min-width: 180px; }
    .legend-row { display: flex; justify-content: space-between; font-size: 0.84rem; color: #334155; }
    .legend-val { font-weight: 600; color: #0f2537; }

    .data-table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
    .data-table th, .data-table td { padding: 10px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .data-table th { color: #64748b; font-weight: 600; font-size: 0.8rem; }
    .badge-amber { background: #fef3c7; color: #92400e; padding: 2px 8px; border-radius: 999px; font-size: 0.78rem; font-weight: 600; }
    .empty-note { text-align: center !important; color: #94a3b8; padding: 20px !important; font-size: 0.85rem; }
  `]
})
export class DashboardComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);

  protected readonly summary = signal<DashboardSummary | null>(null);
  protected readonly loading = signal(false);
  protected readonly errorMsg = signal<string | null>(null);

  protected readonly barChartData = computed(() => {
    const trend = this.summary()?.salesTrend ?? [];
    const maxVal = Math.max(10, ...trend.map(t => Math.max(t.revenue, t.grossProfit)));
    return trend.map(t => ({
      ...t,
      revHeight: Math.max(4, (t.revenue / maxVal) * 155),
      profHeight: Math.max(2, (t.grossProfit / maxVal) * 155)
    }));
  });

  protected readonly donutSegments = computed(() => {
    const slices = this.summary()?.categoryBreakdown ?? [];
    const total = slices.reduce((s, c) => s + c.value, 0);
    if (total <= 0) return [];

    const circumference = 2 * Math.PI * 64;
    let offset = 0;

    return slices.map((slice, idx) => {
      const pct = (slice.value / total) * 100;
      const length = (slice.value / total) * circumference;
      const seg = {
        label: this.i18n.lang() === 'ar' ? slice.categoryAr : slice.categoryEn,
        value: slice.value,
        pct,
        color: CHART_PALETTE[idx % CHART_PALETTE.length],
        dashArray: `${length} ${circumference - length}`,
        dashOffset: -offset
      };
      offset += length;
      return seg;
    });
  });

  ngOnInit(): void {
    this.loadSummary();
  }

  protected loadSummary(): void {
    this.loading.set(true);
    this.errorMsg.set(null);

    this.http.get<DashboardSummary>(`${API_BASE_URL}/api/v1/reports/dashboard-summary`).subscribe({
      next: data => {
        this.summary.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.errorMsg.set(
          this.i18n.lang() === 'ar'
            ? 'تعذر تحميل بيانات لوحة التحكم من الخادم.'
            : 'Failed to load dashboard summary from server.'
        );
      }
    });
  }
}
