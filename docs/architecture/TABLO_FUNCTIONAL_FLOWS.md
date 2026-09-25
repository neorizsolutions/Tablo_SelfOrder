# TABLO Functional Flows

### Customer flow
Restaurant QR
→ Public Menu
→ Cart
→ Customer details
→ Checkout
→ Razorpay
→ Payment verification
→ Paid Order
→ PublicOrderToken
→ Counter Scanner
→ Exactly-once billing

### Platform Admin flow
Platform Admin
→ Platform Dashboard
→ Restaurant Management
→ Access Control
→ Audit Logs
→ Exception Logs

### Restaurant flow
Restaurant authentication
→ Dashboard
→ Profile
→ Menu
→ Inventory
→ Orders
→ Scanner/Billing

### Blocked Restaurant Behavior
A blocked restaurant cannot receive orders, and its public menu becomes inaccessible.

### Tenant Isolation
A restaurant admin cannot access orders, menus, or settings of another restaurant.

### Inventory Reservation Expiry
Unpaid reservations expire automatically, releasing the reserved stock back to the inventory.

### Exactly-once Billing
Scanning a paid order token ensures the bill is processed only once to prevent duplicate processing.
