import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { RippleModule } from 'primeng/ripple';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { TableModule } from 'primeng/table';
import { TabViewModule } from 'primeng/tabview';
import { DialogModule } from 'primeng/dialog';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DropdownModule } from 'primeng/dropdown';
import { StyleClassModule } from 'primeng/styleclass';
import { AppRowActionsComponent } from 'src/app/shared/components/row-actions/row-actions.component';
import { StockAdjustmentsRoutingModule } from './stock-adjustments-routing.module';
import { StockAdjustmentListComponent } from './stock-adjustment-list.component';
import { StockAdjustmentFormDialogComponent } from './stock-adjustment-form-dialog.component';
import { StockAdjustmentViewDialogComponent } from './stock-adjustment-view-dialog.component';
import { StockCountTabComponent } from './stock-count-tab.component';

@NgModule({
    imports: [
        CommonModule,
        FormsModule,
        StockAdjustmentsRoutingModule,
        ButtonModule,
        RippleModule,
        InputTextModule,
        InputNumberModule,
        TableModule,
        TabViewModule,
        DialogModule,
        ToastModule,
        TooltipModule,
        ConfirmDialogModule,
        DropdownModule,
        StyleClassModule,
        AppRowActionsComponent,
    ],
    declarations: [
        StockAdjustmentListComponent,
        StockAdjustmentFormDialogComponent,
        StockAdjustmentViewDialogComponent,
        StockCountTabComponent,
    ],
})
export class StockAdjustmentsModule {}
