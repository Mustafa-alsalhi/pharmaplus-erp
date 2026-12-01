import { HttpClient } from '@angular/common/http';
import { AfterViewInit, Component, ElementRef, HostListener, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_BASE_URL } from '../../core/config/api.config';
import { TranslationService } from '../../core/i18n/translation.service';
import { AppIconComponent } from '../../shared/ui/icon.component';

interface BarcodeResult {
  medicineId: string;
  unitOfMeasureId: string;
  unitCode: string;
  sku: string;
  arabicName: string;
  englishName: string;
  sellingPrice: number;
}

interface CartLine {
  medicineId: string;
  unitOfMeasureId: string;
  name: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  discount: number;
}

@Component({
  selector: 'app-pos',
  standalone: true,
  imports: [FormsModule, AppIconComponent],
  template: `
    <div class="pos-container">
      <div class="pos-header">
        <div>
          <h2>{{ i18n.t('nav.pos') }}</h2>
          <span class="shortcut-hint">F2: Focus Barcode | Enter: Scan | F4: Checkout | Esc: Clear</span>
        </div>
        <span class="fefo-badge">FEFO Active</span>
      </div>

      @if (statusMsg()) {
        <div class="status-banner" [class.error]="isError()">{{ statusMsg() }}</div>
      }

      <div class="pos-grid">
        <div class="pos-left">
          <div class="search-bar">
            <input
              #barcodeInput
              type="text"
              autofocus
              [(ngModel)]="barcodeQuery"
              (keyup.enter)="onScanBarcode()"
              [placeholder]="i18n.lang() === 'ar' ? 'امسح الباركود (مثلاً 628100100001)...' : 'Scan barcode (e.g. 628100100001)...'"
            />
            <button type="button" class="btn-primary" (click)="onScanBarcode()">
              {{ i18n.lang() === 'ar' ? 'إضافة' : 'Add' }}
            </button>
          </div>

          <table class="cart-table">
            <thead>
              <tr>
                <th>SKU</th>
                <th>{{ i18n.lang() === 'ar' ? 'الصنف' : 'Item' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'الكمية' : 'Qty' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'السعر' : 'Price' }}</th>
                <th>{{ i18n.lang() === 'ar' ? 'الإجمالي' : 'Total' }}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (line of cart(); track line.medicineId) {
                <tr>
                  <td><code>{{ line.sku }}</code></td>
                  <td>{{ line.name }}</td>
                  <td>
                    <input type="number" min="1" [(ngModel)]="line.quantity" (ngModelChange)="refreshTotals()" class="qty-input" />
                  </td>
                  <td>\${{ line.unitPrice.toFixed(2) }}</td>
                  <td>\${{ (line.quantity * line.unitPrice - line.discount).toFixed(2) }}</td>
                  <td>
                    <button type="button" class="btn-remove" (click)="removeLine(line.medicineId)" aria-label="Remove">
                      <app-icon name="close" [size]="15" />
                    </button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6" class="empty-cell">
                    {{ i18n.lang() === 'ar' ? 'السلة فارغة — امسح الباركود للبدء' : 'Cart is empty — scan a barcode to start' }}
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="pos-right">
          <h3>{{ i18n.lang() === 'ar' ? 'ملخص الفاتورة' : 'Invoice Summary' }}</h3>
          <div class="summary-row">
            <span>{{ i18n.lang() === 'ar' ? 'طريقة الدفع' : 'Payment Method' }}</span>
            <select [(ngModel)]="paymentMethod" class="select-input">
              <option [ngValue]="1">{{ i18n.lang() === 'ar' ? 'نقدي (Cash)' : 'Cash' }}</option>
              <option [ngValue]="2">{{ i18n.lang() === 'ar' ? 'بطاقة (Card)' : 'Card' }}</option>
            </select>
          </div>
          <div class="summary-row total">
            <span>{{ i18n.lang() === 'ar' ? 'الإجمالي المستحق' : 'Grand Total' }}</span>
            <strong>\${{ grandTotal().toFixed(2) }}</strong>
          </div>
          <button type="button" class="btn-checkout" [disabled]="cart().length === 0 || submitting()" (click)="checkout()">
            {{ submitting()
              ? (i18n.lang() === 'ar' ? 'جاري الترحيل...' : 'Processing...')
              : (i18n.lang() === 'ar' ? 'إتمام الدفع (F4)' : 'Complete Checkout (F4)') }}
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .pos-container { display: flex; flex-direction: column; gap: 16px; }
    .pos-header { display: flex; justify-content: space-between; align-items: center; background: #fff; padding: 16px 20px; border-radius: 12px; border: 1px solid #e2e8f0; }
    .pos-header h2 { margin: 0 0 4px 0; color: #0f2537; }
    .shortcut-hint { font-size: 0.8rem; color: #64748b; }
    .fefo-badge { background: #dcfce7; color: #166534; padding: 4px 12px; border-radius: 999px; font-weight: 600; font-size: 0.82rem; }
    .status-banner { padding: 10px 14px; border-radius: 8px; background: #dcfce7; color: #166534; font-weight: 600; font-size: 0.9rem; }
    .status-banner.error { background: #fee2e2; color: #991b1b; }
    .pos-grid { display: grid; grid-template-columns: 2fr 1fr; gap: 16px; }
    .pos-left, .pos-right { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 18px; }
    .search-bar { display: flex; gap: 10px; margin-bottom: 16px; }
    .search-bar input { flex: 1; padding: 10px 14px; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.95rem; }
    .btn-primary { background: #0d9488; color: #fff; border: none; border-radius: 8px; padding: 10px 18px; cursor: pointer; font-weight: 600; }
    .cart-table { width: 100%; border-collapse: collapse; }
    .cart-table th, .cart-table td { padding: 10px 8px; border-bottom: 1px solid #e2e8f0; text-align: start; }
    .qty-input { width: 64px; padding: 4px 8px; border: 1px solid #cbd5e1; border-radius: 6px; }
    .select-input { padding: 6px 10px; border: 1px solid #cbd5e1; border-radius: 6px; }
    .btn-remove { background: transparent; border: none; color: #dc2626; cursor: pointer; font-weight: 700; }
    .empty-cell { text-align: center !important; color: #94a3b8; padding: 32px !important; }
    .summary-row { display: flex; justify-content: space-between; align-items: center; padding: 10px 0; border-bottom: 1px solid #f1f5f9; }
    .summary-row.total { font-size: 1.2rem; color: #0f2537; border-bottom: none; margin-top: 8px; }
    .btn-checkout { width: 100%; margin-top: 16px; padding: 14px; background: #0f2537; color: #fff; border: none; border-radius: 10px; font-size: 1rem; font-weight: 700; cursor: pointer; }
    .btn-checkout:disabled { opacity: 0.5; cursor: not-allowed; }
  `]
})
export class PosComponent implements OnInit, AfterViewInit {
  protected readonly i18n = inject(TranslationService);
  private readonly http = inject(HttpClient);
  private readonly barcodeInput = viewChild<ElementRef<HTMLInputElement>>('barcodeInput');

  protected barcodeQuery = '';
  protected paymentMethod = 1;
  protected readonly cart = signal<CartLine[]>([]);
  protected readonly submitting = signal(false);
  protected readonly statusMsg = signal<string | null>(null);
  protected readonly isError = signal(false);

  private branchId = '';
  private warehouseId = '';

  protected readonly grandTotal = computed(() =>
    this.cart().reduce((sum, l) => sum + (l.quantity * l.unitPrice - l.discount), 0)
  );

  ngOnInit(): void {
    this.loadPosContext();
  }

  private loadPosContext(): void {
    this.http.get<{ branchId: string; warehouseId: string }>(`${API_BASE_URL}/api/v1/pos/context`).subscribe({
      next: ctx => {
        this.branchId = ctx.branchId;
        this.warehouseId = ctx.warehouseId;
      },
      error: () => {
        // Fallback if server hasn't been restarted with /pos/context yet
        this.http.get<{ id: string; isMainBranch: boolean }[]>(`${API_BASE_URL}/api/v1/branches`).subscribe({
          next: branches => {
            const main = branches.find(b => b.isMainBranch) ?? branches[0];
            if (!main) return;
            this.branchId = main.id;
            this.http.get<{ warehouses: { id: string; isDefault: boolean }[] }>(`${API_BASE_URL}/api/v1/branches/${main.id}`).subscribe({
              next: detail => {
                const wh = detail.warehouses.find(w => w.isDefault) ?? detail.warehouses[0];
                if (wh) this.warehouseId = wh.id;
              }
            });
          }
        });
      }
    });
  }

  ngAfterViewInit(): void {
    this.focusBarcodeInput();
  }

  @HostListener('window:keydown', ['$event'])
  handleShortcut(event: KeyboardEvent): void {
    if (event.key === 'F2') {
      event.preventDefault();
      this.focusBarcodeInput();
    } else if (event.key === 'Escape') {
      this.barcodeQuery = '';
      this.focusBarcodeInput();
    } else if (event.key === 'F4' && this.cart().length > 0) {
      event.preventDefault();
      this.checkout();
    }
  }

  protected focusBarcodeInput(): void {
    setTimeout(() => this.barcodeInput()?.nativeElement.focus(), 0);
  }

  protected onScanBarcode(): void {
    const code = this.barcodeQuery.trim();
    if (!code) return;
    this.statusMsg.set(null);

    this.http.get<BarcodeResult>(`${API_BASE_URL}/api/v1/medicines/by-barcode/${encodeURIComponent(code)}`).subscribe({
      next: med => {
        const displayName = this.i18n.lang() === 'ar' ? med.arabicName : med.englishName;
        this.cart.update(lines => {
          const existing = lines.find(l => l.medicineId === med.medicineId);
          if (existing) {
            existing.quantity += 1;
            return [...lines];
          }
          return [...lines, {
            medicineId: med.medicineId,
            unitOfMeasureId: med.unitOfMeasureId,
            name: displayName,
            sku: med.sku,
            quantity: 1,
            unitPrice: med.sellingPrice,
            discount: 0
          }];
        });
        this.barcodeQuery = '';
        this.focusBarcodeInput();
      },
      error: () => {
        this.isError.set(true);
        this.statusMsg.set(this.i18n.lang() === 'ar' ? `الباركود غير موجود: ${code}` : `Barcode not found: ${code}`);
        this.focusBarcodeInput();
      }
    });
  }

  protected checkout(): void {
    if (this.cart().length === 0) return;
    if (!this.branchId || !this.warehouseId) {
      this.isError.set(true);
      this.statusMsg.set(
        this.i18n.lang() === 'ar'
          ? 'تعذر تحديد الفرع أو المستودع من الخادم. تأكد من إعادة تشغيل PharmaPlus.API ثم حدّث الصفحة.'
          : 'Branch or warehouse context is not loaded. Please restart PharmaPlus.API and refresh.'
      );
      this.loadPosContext();
      return;
    }
    this.submitting.set(true);
    this.statusMsg.set(null);

    const invNum = `POS-${Date.now()}`;
    const payload = {
      branchId: this.branchId,
      warehouseId: this.warehouseId,
      cashShiftId: null,
      customerId: null,
      invoiceNumber: invNum,
      idempotencyKey: crypto.randomUUID(),
      items: this.cart().map(l => ({
        medicineId: l.medicineId,
        unitOfMeasureId: l.unitOfMeasureId,
        quantity: l.quantity,
        discountAmount: l.discount,
        taxAmount: 0
      })),
      payments: [{ method: this.paymentMethod, amount: this.grandTotal() }]
    };

    this.http.post<{ invoiceNumber: string; grandTotal: number }>(`${API_BASE_URL}/api/v1/pos/checkout`, payload).subscribe({
      next: res => {
        this.submitting.set(false);
        this.isError.set(false);
        this.statusMsg.set(
          this.i18n.lang() === 'ar'
            ? `تم إصدار الفاتورة ${res.invoiceNumber} بنجاح ($${res.grandTotal.toFixed(2)}) وتخصيص المخزون عبر FEFO.`
            : `Invoice ${res.invoiceNumber} completed ($${res.grandTotal.toFixed(2)}) with FEFO allocation.`
        );
        this.cart.set([]);
        this.focusBarcodeInput();
      },
      error: err => {
        this.submitting.set(false);
        this.isError.set(true);
        this.statusMsg.set(err?.error?.message ?? 'Checkout failed.');
      }
    });
  }

  protected removeLine(id: string): void {
    this.cart.update(lines => lines.filter(l => l.medicineId !== id));
  }

  protected refreshTotals(): void {
    this.cart.update(lines => [...lines]);
  }
}
