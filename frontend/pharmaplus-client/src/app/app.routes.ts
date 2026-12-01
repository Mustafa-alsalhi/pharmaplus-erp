import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { AppShellComponent } from './core/layout/app-shell.component';
import { LoginComponent } from './features/auth/login.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { PosComponent } from './features/pos/pos.component';
import { MedicinesComponent } from './features/medicines/medicines.component';
import { InventoryComponent } from './features/inventory/inventory.component';
import { PurchasingComponent } from './features/purchasing/purchasing.component';
import { SalesComponent } from './features/sales/sales.component';
import { CashComponent } from './features/cash/cash.component';
import { AccountingComponent } from './features/accounting/accounting.component';
import { ReportsComponent } from './features/reports/reports.component';
import { SettingsComponent } from './features/settings/settings.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: AppShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: DashboardComponent },
      { path: 'pos', component: PosComponent },
      { path: 'medicines', component: MedicinesComponent },
      { path: 'inventory', component: InventoryComponent },
      { path: 'purchasing', component: PurchasingComponent },
      { path: 'sales', component: SalesComponent },
      { path: 'cash', component: CashComponent },
      { path: 'accounting', component: AccountingComponent },
      { path: 'reports', component: ReportsComponent },
      { path: 'settings', component: SettingsComponent },
      { path: '**', redirectTo: 'dashboard' }
    ]
  }
];
