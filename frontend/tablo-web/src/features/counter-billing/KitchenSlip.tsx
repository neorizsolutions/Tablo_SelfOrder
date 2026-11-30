import type { CounterBillResponse } from '../../services/api/counterBillingApi';

export function KitchenSlip({ bill, reprint = false }: { bill: CounterBillResponse; reprint?: boolean }) {
  return (
    <section className="mt-6 border-t-2 border-dashed border-black pt-4 text-black [break-before:avoid]">
      <header className="text-center mb-3 [break-inside:avoid]">
        <p className="text-xs mb-3">Tear here — Kitchen copy below</p>
        <h2 className="text-base font-bold break-words">{bill.restaurantName}</h2>
        <h3 className="text-lg font-bold">KITCHEN ORDER (KOT)</h3>
        {reprint && <p className="text-sm font-bold">DUPLICATE / REPRINT</p>}
        <p className="text-base font-bold break-words">Bill: {bill.orderNumber}</p>
        <p className="text-[11px]">{new Date(bill.createdAtUtc || bill.paidAtUtc).toLocaleString()}</p>
        {bill.fulfillmentType && (
          <p className="text-base font-bold mt-1">{bill.fulfillmentType === 'DineIn' ? 'DINE IN' : 'TAKEAWAY'}</p>
        )}
        {bill.customerName && <p className="text-xs break-words">Customer: {bill.customerName}</p>}
      </header>
      <div className="flex justify-between border-y border-dashed border-black py-1 font-bold text-sm">
        <span>Item</span><span>Qty</span>
      </div>
      {(bill.items || []).map((item, index) => (
        <div key={index} className="py-2 border-b border-dotted border-black [break-inside:avoid]">
          <div className="flex gap-3 justify-between text-base font-bold">
            <span className="min-w-0 break-words">{item.itemName}</span>
            <span className="shrink-0">{item.quantity}</span>
          </div>
          {(item.modifiers || []).map((modifier, modifierIndex) => (
            <p key={modifierIndex} className="pl-2 text-sm break-words">+ {modifier.name}</p>
          ))}
        </div>
      ))}
      <p className="text-center text-xs pt-3">Kitchen copy — Not a payment receipt</p>
    </section>
  );
}
