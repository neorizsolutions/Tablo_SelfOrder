import type { CounterBillResponse } from '../../services/api/counterBillingApi';
import { KitchenSlip } from './KitchenSlip';

interface ThermalReceiptProps {
  bill: CounterBillResponse;
  reprint?: boolean;
}

/**
 * Shared 80mm thermal receipt + kitchen slip print template for order/report reprints.
 */
export function ThermalReceipt({ bill, reprint = true }: ThermalReceiptProps) {
  return (
    <div className="connected-thermal-receipt hidden print:block text-black bg-white p-2 font-mono text-xs w-[80mm] mx-auto leading-tight">
      <div className="text-center pb-2 border-b border-black border-dashed">
        <h2 className="text-base font-bold uppercase tracking-wider">
          {bill.restaurantName}
        </h2>
        {bill.restaurantAddress && (
          <p className="text-[10px] mt-0.5">
            {bill.restaurantAddress}
          </p>
        )}
        {bill.restaurantPhone && (
          <p className="text-[10px]">
            Tel: {bill.restaurantPhone}
          </p>
        )}
        <p className="text-sm font-bold mt-1">
          {bill.paymentStatus === 'Paid' ? 'PAID RECEIPT — REPRINT' : 'UNPAID BILL — REPRINT'}
        </p>
      </div>

      <div className="py-2 border-b border-black border-dashed space-y-0.5 text-[11px]">
        <div className="flex justify-between">
          <span>Bill No:</span>
          <span className="font-bold">{bill.orderNumber}</span>
        </div>
        <div className="flex justify-between">
          <span>Date:</span>
          <span>
            {new Date(bill.createdAtUtc || bill.paidAtUtc).toLocaleString()}
          </span>
        </div>
        <div className="flex justify-between">
          <span>Staff:</span>
          <span>{bill.cashierName || 'Staff'}</span>
        </div>
        {bill.fulfillmentType && (
          <p>Order type: {bill.fulfillmentType === 'DineIn' ? 'Dine in' : 'Takeaway'}</p>
        )}
        {bill.customerName && (
          <div className="flex justify-between">
            <span>Customer:</span>
            <span>{bill.customerName}</span>
          </div>
        )}
        {bill.customerPhone && (
          <div className="flex justify-between">
            <span>Phone:</span>
            <span>{bill.customerPhone}</span>
          </div>
        )}
      </div>

      {/* Line Items */}
      <div className="py-2 border-b border-black border-dashed">
        <div className="flex justify-between font-bold text-[11px] pb-1 border-b border-black border-dotted mb-1">
          <span>Item</span>
          <span>Qty x Price</span>
          <span>Total</span>
        </div>
        {(bill.items || []).map((item, idx) => (
          <div key={idx} className="mb-1 text-[11px]">
            <div className="flex justify-between font-semibold">
              <span className="truncate max-w-[40mm]">
                {item.itemName}
              </span>
              <span>
                {item.quantity} x ₹{item.unitPrice.toFixed(2)}
              </span>
              <span>₹{item.lineTotal.toFixed(2)}</span>
            </div>
            {(item.modifiers || []).map((mod, mIdx) => (
              <div key={mIdx} className="text-[9px] text-gray-700 pl-2 flex justify-between">
                <span>+ {mod.name}</span>
                <span>₹{mod.price.toFixed(2)}</span>
              </div>
            ))}
          </div>
        ))}
      </div>

      {/* Pricing Totals */}
      <div className="py-2 border-b border-black border-dashed space-y-1 text-[11px]">
        <div className="flex justify-between">
          <span>Subtotal:</span>
          <span>₹{bill.subtotal.toFixed(2)}</span>
        </div>
        {(bill.tax ?? 0) > 0 && (
          <div className="flex justify-between">
            <span>Tax:</span>
            <span>₹{bill.tax.toFixed(2)}</span>
          </div>
        )}
        {(bill.serviceCharge ?? 0) > 0 && (
          <div className="flex justify-between">
            <span>Service Charge:</span>
            <span>
              ₹{bill.serviceCharge.toFixed(2)}
            </span>
          </div>
        )}
        <div className="flex justify-between text-sm font-bold pt-1 border-t border-black border-dotted">
          <span>TOTAL:</span>
          <span>₹{bill.total.toFixed(2)}</span>
        </div>
        {bill.paymentStatus === 'Paid' ? (
          <>
            <p className="font-bold">Payment: {bill.paymentMethod}</p>
            {(bill.payments || []).map(part => (
              <div key={part.method} className="flex justify-between">
                <span>{part.method}:</span>
                <span>₹{part.amount.toFixed(2)}</span>
              </div>
            ))}
            {bill.changeGiven > 0 && (
              <div className="flex justify-between">
                <span>Change:</span>
                <span>₹{bill.changeGiven.toFixed(2)}</span>
              </div>
            )}
          </>
        ) : (
          <p className="font-bold">UNPAID — Amount due: ₹{bill.total.toFixed(2)}</p>
        )}
      </div>

      <div className="pt-3 text-center text-[10px]">
        <p>Thank you for visiting!</p>
        <p className="mt-0.5">Please visit us again.</p>
      </div>
      <KitchenSlip bill={bill} reprint={reprint} />
    </div>
  );
}
