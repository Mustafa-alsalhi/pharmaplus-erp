import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';

interface BatchRow {
  id: string;
  batchNumber: string;
  expiryDate: string;
  receivedQuantity: number;
  availableQuantity: number;
  unitCost: number;
  sellingPrice: number;
  status: number;
}

interface MovementRow {
  id: string;
  transactionType: number;
  quantityDelta: number;
  balanceAfter: number;
  unitCost: number;
  referenceType: string;
  notes: string | null;
  occurredAtUtc: string;
}

@Component({
  selector: 'app-inventory',
  standalone: true,
  template: `
    <div class="page-card">
      <div class="page-header">
        <h2>{{ i18n.t('nav.inventory') }}</h2>
        <div class="tab-bar">
          <button type="button" class="tab-btn" [class.active]="tab() === 'batches'" (click)="tab.set('batches')">
            {{ i18n.lang() === 'ar' ? 'التشغيلات (FEFO)' : 'Batches (FEFO)' }}
          </button>
          <button type="button" class="tab-btn" [class.active]="tab() === 'movements'" (click)="loadMovements()">
            {{ i18n.lang() === 'ar' ? 'سجل حركات المخزون' : 'Stock Movements Ledger' }}
          </button>
        </div>
      </div>

      @if (tab() === 'batches') {
        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'رقم التشغيلة' : 'Batch #' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'تاريخ الانتهاء' : 'Expiry Date' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'المستلم' : 'Received' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'المتاح' : 'Available' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'التكلفة' : 'Unit Cost' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'سعر البيع' : 'Selling Price' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (b of batches(); track b.id) {
              <tr>
                <td><code>{{ b.batchNumber }}</code></td>
                <td>{{ b.expiryDate }}</td>
                <td>{{ b.receivedQuantity }}</td>
                <td><strong>{{ b.availableQuantity }}</strong></td>
                <td>\${{ b.unitCost.toFixed(2) }}</td>
                <td>\${{ b.sellingPrice.toFixed(2) }}</td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="empty">{{ i18n.lang() === 'ar' ? 'لا توجد تشغيلات' : 'No batches found' }}</td></tr>
            }
          </tbody>
        </table>
      } @else {
        <table class="data-table">
          <thead>
            <tr>
              <th>{{ i18n.lang() === 'ar' ? 'التاريخ' : 'Date' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'المرجع' : 'Reference' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'التغير' : 'Delta' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'الرصيد بعد' : 'Balance After' }}</th>
              <th>{{ i18n.lang() === 'ar' ? 'ملاحظات' : 'Notes' }}</th>
            </tr>
          </thead>
          <tbody>
            @for (m of movements(); track m.id) {
              <tr>
                <td>{{ m.occurredAtUtc.slice(0, 16).replace('T', ' ') }}</td>
                <td><code>{{ m.referenceType }}</code></td>
                <td [class.pos]="m.quantityDelta > 0" [class.neg]="m.quantityDelta < 0">
                  {{ m.quantityDelta > 0 ? '+' : '' }}{{ m.quantityDelta }}
                </td>
                <td><strong>{{ m.balanceAfter }}</strong></td>
                <td>{{ m.notes ?? '-' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">{{ i18n.lang() === 'ar' ? 'لا توجد حركات' : 'No movements found' }}</td></tr>
            }
          </tbody>
        </table>
      }
    </div>
  `,
  styles: [`
    .page-card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; flex-wrap: wrap; gap: 10px; }
    .page-header h2 { margin: 0; color: #0f2537; }
    .tab-bar { display: flex; gap: 8px; }
    .tab-btn { border: 1px solid #cbd5e1; background: #fff; color: #0f2537; padding: 7px 14px; border-radius: 8px; cursor: pointer; font-weight: 600; }
    .tab-btn.active { background: #0f2537; color: #fff; border-color: #0f2537; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    .data-table th, .data-table td { padding: 10px 8px; border-bottom: 1px solid #f1f5f9; text-align: start; }
    .pos { color: #15803d; font-weight: 700; }
    .neg { color: #b91c1c; font-weight: 700; }
    .empty { text-align: center !important; color: #94a3b8; padding: 24px !important; }
  `]
})
export class InventoryComponent implements OnInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  protected readonly tab = signal<'batches' | 'movements'>('batches');
  protected readonly batches = signal<BatchRow[]>([]);
  protected readonly movements = signal<MovementRow[]>([]);

  ngOnInit(): void {
    this.http.get<BatchRow[]>(`${API_BASE_URL}/api/v1/inventory/batches`).subscribe({
      next: rows => this.batches.set(rows)
    });
  }

  protected loadMovements(): void {
    this.tab.set('movements');
    this.http.get<MovementRow[]>(`${API_BASE_URL}/api/v1/inventory/movements?take=50`).subscribe({
      next: rows => this.movements.set(rows)
    });
  }
}
