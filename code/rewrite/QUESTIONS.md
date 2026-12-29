# Questions for the review

All of these are decided. The question, example and suggestion are as they were before the review, and the decision is the last line of each. Where the decision is to keep something, the new app does what the old app does. File names are in `code/legacy/RentalTrack.Web` unless they start with `Database/`. Questions about money come first.

## Money

### 1. Should 13 days cost more than 14?
Extra days after a full week aren't capped at the week price, so rentals of 12 or 13 days cost more than 14 days.
- **Example:** a Scissor Lift ($145 a day, $580 a week) is $1,450.00 for 13 days and $1,160.00 for 14.
- **Where:** `RentalConfirm.aspx.vb:12-19`, `RentalNewItems.aspx.vb:29-44`, `Database/03_procs_rentals.sql:127-148`
- **Suggestion:** cap the extra days at one week's price. 13 days would be $1,160.00. The extension price is worked out in a stored procedure, so that has to change too.
- **Tests that would change:** `NewRentals.Price_by_number_of_days` (12 and 13 days), `RentalChanges.Extension_price_by_number_of_days` (13 days), `RentalChanges.Extending_prices_the_whole_rental_again`
- **Decision (2026-12-29):** it's a bug, fix it. The extra days are capped at one week's price, for new rentals and extensions. 13 days for the Scissor Lift is now $1,160.00. Approved as the only database change: `code/rewrite/database/usp_Rental_CalcAmount_Capped.sql`. It also lowers other prices with 5 or 6 extra days, such as 90 days from $7,830.00 to $7,540.00, and `RentalChanges.Only_a_manager_can_extend_past_the_longest_rental` changed too.

### 2. Is the late fee meant to be the only charge for late days?
A late rental pays 5% or 10% of the daily rate for each late day after the first. The late days aren't charged as rental days.
- **Example:** R-2042, an Excavator at $310.00 a day, is 4 days late today. The customer pays $93.00 for those 4 days, not $1,240.00.
- **Where:** `RentalReturn.aspx.vb:28-35`, `Database/06_procs_returns.sql:22-33`
- **Suggestion:** confirm it's intended. It's much cheaper for a customer to return late than to extend.
- **Tests that would change:** `Returns.Late_fee_starts_on_the_second_day_late`, `Returns.Late_fee_uses_the_categorys_percent`, and the invoice tests with late fees
- **Decision (2026-12-29):** keep. It's intended. The late fee is the only charge for late days.

### 3. Should extending an overdue rental remove its late fee, and skip the credit and hold checks?
An overdue rental can be extended by anyone. The late days are then charged as normal rental days, with no late fee. Credit limit and hold aren't checked.
- **Example:** R-2041 is 5 days late with a late fee of $29.00. Extended to 10/20/2026 it's not late, and the rental goes from $580.00 to $1,450.00. That works even if Hill Roofing is on hold with a credit limit of $0.
- **Where:** `RentalExtend.aspx.vb:16-33`
- **Suggestion:** use the same hold and credit checks as a new rental, with managers allowed past them.
- **Tests that would change:** `RentalChanges.Extending_ignores_the_credit_limit_and_a_hold`
- **Decision (2026-12-29):** use the suggestion. Same hold and credit checks as a new rental, and managers can go past them.

### 4. After part of a rental is back, should extending charge for the part that's back?
An extension prices the full quantity again up to the new date, including items already returned.
- **Example:** R-2047 is two Light Towers. One comes back on 10/19, and the rental is extended to 10/28. The price becomes $1,800.00, which is 15 days for both.
- **Where:** `Database/03_procs_rentals.sql:127-159`
- **Suggestion:** charge returned items only up to the old due date. This needs a stored procedure change.
- **Tests that would change:** `RentalChanges.Extending_after_a_part_return_charges_for_everything`
- **Decision (2026-12-29):** keep for now. On the list for after the switch.

### 5. Should half cents in late fees go up, like everywhere else?
Late fees round an exact half cent to the even cent. Discounts, tax and damage round it up.
- **Example:** R-2043 (Compactor, $66.70 a day, 5%) returned today has a fee of 3 x $3.335 = $10.005. It's saved as $10.00. Rounded up it would be $10.01.
- **Where:** `RentalReturn.aspx.vb:34`, `rptOverdue.aspx.vb:30`
- **Suggestion:** round up, to match the rest.
- **Tests that would change:** `Returns.Late_fee_with_a_half_cent_goes_to_the_even_cent` (10/19), `ReportsAndLists.Overdue_estimates_the_late_fee`
- **Decision (2026-12-29):** use the suggestion. Half cents go up.

### 6. Should damage be taxed?
Tax is charged on rental and late fees, but not on damage.
- **Example:** R-2040 has $540.00 rental and $138.00 damage. Tax is $32.40. With damage it would be $40.68.
- **Where:** `Database/07_procs_billing.sql:101`, `InvoiceCreate.aspx.vb:53`
- **Suggestion:** ask your accountant. It can differ by state.
- **Tests that would change:** `Invoices.Damage_is_billed_but_not_taxed`
- **Decision (2026-12-29):** keep. Damage isn't taxed.

### 7. Is the limit on damage charges right, and should staff be told about it?
A charge is lowered to the replacement value of one unit without a message, and Calculate shows the higher amount. The limit is for each charge, so two charges can add up to more than the item is worth.
- **Example:** on R-2043 a repair cost of $5,000 shows "Customer charge $5,750.00" but saves $2,400.00. Two charges of $3,000 save $4,800.00 for a Compactor worth $2,400.00.
- **Where:** `Database/06_procs_returns.sql:62-74`, `DamageCharge.aspx.vb:41-46`
- **Suggestion:** show the lowered amount in Calculate, and limit the total for each item.
- **Tests that would change:** `DamageCharges.Charge_stops_at_the_replacement_value_but_the_calculated_amount_does_not_show_that`, `DamageCharges.The_replacement_value_limit_is_for_each_charge_not_for_the_rental`
- **Decision (2026-12-29):** use the suggestion. Calculate shows the lowered amount, and the limit is for all charges on an item together.

### 8. Should the app stop the same invoice being paid twice?
The balance is read when the page opens and isn't checked again. Two people posting at the same time both succeed.
- **Example:** INV-5888 is $1,047.35. Two people each post $1,047.35, and the invoice shows $2,094.70 paid.
- **Where:** `PaymentEntry.aspx.vb:21,44-45`, and the same for credits in `CreditMemo.aspx.vb:11,17`
- **Suggestion:** check the balance again when saving and refuse the second one.
- **Tests that would change:** `PaymentsAndCredits.Two_people_can_both_take_the_full_payment`
- **Decision (2026-12-29):** use the suggestion. If the balance changed since the page opened, the payment or credit is refused and the new balance is shown.

### 9. Should the app stop the same rental being returned twice?
What's out is read when the page opens and isn't checked again.
- **Example:** two people return R-2041 at the same time. The late fee becomes $58.00 instead of $29.00, and Main Yard shows 7 Scissor Lifts on hand when one of its 7 is in the shop.
- **Where:** `RentalReturn.aspx.vb:17,72,84-90`, `Database/06_procs_returns.sql:15-21`
- **Suggestion:** check again when saving and refuse the second one.
- **Tests that would change:** `Returns.Two_people_returning_the_same_rental_at_once_both_count`
- **Decision (2026-12-29):** use the suggestion. If what's out or the due date changed since the page opened, the return is refused.

### 10. Should an invoice pick up charges added after its preview was opened?
The invoice is made from the preview. Damage added in the meantime is left off.
- **Example:** one person opens the preview for R-2037. Another adds $115.00 of damage. The invoice is $636.32, and the $115.00 is only billed if a manager voids the invoice and makes it again.
- **Where:** `InvoiceCreate.aspx.vb:47,71,80-82`
- **Suggestion:** if anything changed, show the new preview and ask the person to click Create again.
- **Tests that would change:** `Invoices.Damage_added_after_the_preview_is_left_off_the_invoice`
- **Decision (2026-12-29):** use the suggestion. The new preview is shown, and the person clicks Create Invoice again.

### 11. Should amounts be limited to whole cents?
Payments, credits and repair costs accept fractions of a cent.
- **Example:** a payment of 10.005 on INV-5888 is saved as 10.005, which leaves a balance of $1,037.345.
- **Where:** `PaymentEntry.aspx.vb:59`, `CreditMemo.aspx.vb:25`, `DamageCharge.aspx.vb:52`
- **Suggestion:** refuse more than two decimals.
- **Tests that would change:** `PaymentsAndCredits.A_payment_up_to_the_balance_is_taken` (10.005)
- **Decision (2026-12-29):** use the suggestion. Payments, credits and repair costs with more than two decimals are refused.

### 12. Should counter staff be able to change credit limits and the tax-exempt box?
Counter staff can't go over a credit limit, but they can raise the limit and then write the rental. They can also make a customer tax exempt.
- **Example:** CTR1 can change Hill Roofing's limit from $15,000.00 to $99,999.00.
- **Where:** `CustomerEdit.aspx.vb:59-81`
- **Suggestion:** managers only for both.
- **Tests that would change:** `CustomerRecords.Counter_staff_can_change_the_credit_limit_to_any_number`, `CustomerRecords.Adding_a_customer`
- **Decision (2026-12-29):** use the suggestion. Only managers can change the credit limit and the tax-exempt box.

### 13. Should anyone be able to cancel an overdue rental, or delete damage charges?
Cancelling sets the rental to $0.00. Anyone can do it as long as nothing is back, even when the rental is overdue. Anyone can also delete a damage charge.
- **Example:** CTR3 can cancel R-2042, which is 4 days late, and the $1,240.00 is gone.
- **Where:** `RentalView.aspx.vb:83-92`, `DamageCharge.aspx.vb:61-64`
- **Suggestion:** managers only once the rental has started.
- **Tests that would change:** `RentalChanges.Buttons_depend_on_the_status`, `RentalChanges.Cancelling_puts_stock_back_and_clears_the_amount`
- **Decision (2026-12-29):** use the suggestion. Once a rental has started, only managers can cancel it or delete its damage charges.

### 14. What should happen to damage on a cancelled rental?
The damage charge stays on the rental, but a cancelled rental can't be invoiced, so it's never billed.
- **Example:** R-2041 with $115.00 of damage, then cancelled, still shows $115.00 damage and has no Invoice button.
- **Where:** `Database/03_procs_rentals.sql:167-183`, `RentalView.aspx.vb:55-61`
- **Suggestion:** don't allow cancelling a rental that has damage.
- **Tests that would change:** `DamageCharges.Cancelling_a_rental_keeps_its_damage_charge`
- **Decision (2026-12-29):** use the suggestion. A rental with damage can't be cancelled.

### 15. Should an early return cost less?
The price stays the same however early the equipment comes back.
- **Example:** R-2055 is a Scissor Lift 32 ft for 14 days, $1,520.00. Returned after one day it's still $1,520.00.
- **Where:** `Database/06_procs_returns.sql:22-33`
- **Suggestion:** confirm it's intended.
- **Tests that would change:** `Returns.Returning_on_time_has_no_late_fees`, `Returns.Late_fee_starts_on_the_second_day_late` (10/7 and 10/13)
- **Decision (2026-12-29):** keep. It's intended. An early return costs the same.

### 16. Should a rental keep the late fee percent it started with?
The rates are fixed when the rental is written, but the late fee percent is always the category's percent today.
- **Example:** if Aerial Lifts goes from 5% to 7.5%, the fee for R-2041 goes from $29.00 to $43.50.
- **Where:** `Database/06_procs_returns.sql:7-13`
- **Suggestion:** keep it, or save the percent on the rental. That needs a new column.
- **Tests that would change:** `Returns.Late_fee_uses_the_categorys_percent_today_and_the_rentals_own_daily_rate`
- **Decision (2026-12-29):** keep.

### 17. Should credit used include tax and discount on rentals that aren't invoiced yet?
Open invoices count with tax and discount. Rentals not invoiced yet count without them.
- **Example:** R-2039 for Tallgrass Electric counts as $450.00. Its invoice will be $433.35.
- **Where:** `Database/03_procs_rentals.sql:117-126`
- **Suggestion:** keep it. The difference is small.
- **Tests that would change:** `NewRentals.Credit_used_is_open_invoices_plus_rentals_not_invoiced_yet`
- **Decision (2026-12-29):** keep.

### 18. Should a reversed payment leave a record?
Reversing a payment deletes it. Nothing shows who reversed it or that it existed.
- **Example:** reverse the $1,280.40 card payment on INV-5989 and it's gone from the invoice and the statement.
- **Where:** `InvoiceView.aspx.vb:68-71`, `Database/07_procs_billing.sql:172-180`
- **Suggestion:** record a negative payment with the date and the person. That needs a stored procedure change.
- **Tests that would change:** `PaymentsAndCredits.A_manager_can_reverse_a_payment_which_deletes_it`
- **Decision (2026-12-29):** keep for now. On the list for after the switch.

### 19. Should rates, limits and settings refuse numbers that don't make sense?
Negative rates and limits are accepted. So are decimals in settings that need whole days.
- **Example:** MaxRentalDays can be saved as -1, and then no rental can be written. TermsDays can be saved as 30.5, and then every new invoice fails with an error.
- **Where:** `Settings.aspx.vb:24-42`, `EquipmentEdit.aspx.vb:49-52`, `Categories.aspx.vb:30-34`, `CustomerEdit.aspx.vb:60-63`
- **Suggestion:** refuse negative numbers, and need whole numbers for days.
- **Tests that would change:** `Administration.Changing_settings` (-1), `CustomerRecords.Counter_staff_can_change_the_credit_limit_to_any_number` (-100)
- **Decision (2026-12-29):** use the suggestion. Negative rates, limits and settings are refused, and settings for days need whole numbers.

### 20. Should a void invoice say so when it's printed?
A void invoice prints like any other, with an amount due.
- **Example:** void INV-5888 and print it. It says "Amount due $1,047.35".
- **Where:** `InvoicePrint.aspx:14-30`
- **Suggestion:** print VOID at the top.
- **Tests that would change:** `Invoices.A_void_invoice_still_prints_like_any_other`
- **Decision (2026-12-29):** use the suggestion. A void invoice prints VOID at the top.

### 21. Should an invoice show the discount percent it was made with?
The amount is right, but the label shows the customer's percent today.
- **Example:** INV-6003 has a $195.00 discount, 10% of $1,950.00. If Birchmont Electric changes to 2.5%, the invoice says "Discount 2.5%" next to $195.00.
- **Where:** `InvoiceView.aspx.vb:27`
- **Suggestion:** work the percent out from the amounts on the invoice.
- **Tests that would change:** `Invoices.The_discount_label_shows_the_customers_percent_today`
- **Decision (2026-12-29):** use the suggestion. The percent comes from the amounts on the invoice.

### 22. Should Aging for a past date use the balances from that date?
It uses today's balances and only moves them between the columns.
- **Example:** as of 9/18/2026 the total is $50,769.44, the same as today, and includes invoices made in October.
- **Where:** `Database/08_procs_reports_admin.sql:41-55`
- **Suggestion:** if anyone uses past dates, work out the real balance. That needs a stored procedure change.
- **Tests that would change:** `ReportsAndLists.Aging_columns`
- **Decision (2026-12-29):** keep. Nobody uses Aging for past dates.

### 23. Should Rentals Out show only the amount for what's still out?
After a part return it shows the smaller quantity with the full amount.
- **Example:** with one of two Light Towers back, R-2047 shows quantity 1 and $1,000.00.
- **Where:** `rptRentalsOut.aspx.vb:15-20`
- **Suggestion:** keep it, since the customer still owes the full amount.
- **Tests that would change:** `ReportsAndLists.Rentals_out_shows_the_full_amount_after_a_part_return`
- **Decision (2026-12-29):** keep.

## Everything else

### 24. Is signing in with only an employee code good enough?
There's no password. Anyone who knows a code can sign in as that person, including the admin.
- **Example:** typing ADMIN gives full access to settings, employees and credits.
- **Where:** `Login.aspx.vb:5-9`
- **Suggestion:** add a PIN or use each person's Windows account. Either one needs a database change.
- **Tests that would change:** `Access.Signing_in_shows_who_you_are_and_your_menu`, and the sign-in step all tests share
- **Decision (2026-12-29):** keep for now. On the list for after the switch.

### 25. I kept rentals in separate browser tabs apart. Is that right?
The old app remembers one rental for each user. With two rentals open in two tabs, a button in the first tab acts on the one opened last. The new app uses the rental shown on the page.
- **Example:** open R-2041 in one tab and R-2042 in another. In the old app, Cancel Rental in the first tab cancels R-2042.
- **Where:** `RentalView.aspx.vb:5`, and rule A13 in RULES.md
- **Suggestion:** keep the new way.
- **Tests that would change:** none. No test covers the old way, because the new app differs on purpose.
- **Decision (2026-12-29):** use the suggestion. Tabs stay apart.

### 26. Should paying what's owed take a customer off hold?
The nightly job puts late customers on hold, but only a manager takes them off.
- **Example:** Copper Ridge Builders goes on hold for INV-5843 ($1,484.00). Paying it leaves them on hold.
- **Where:** `Database/07_procs_billing.sql:153-159`, `Database/09_procs_jobs.sql:11-21`
- **Suggestion:** keep it, and show the hold on the payment page.
- **Tests that would change:** `PaymentsAndCredits.Paying_does_not_take_a_customer_off_hold`
- **Decision (2026-12-29):** use the suggestion. Paying doesn't release the hold, and the payment page shows it.

### 27. Should counter staff be able to edit customers who have more than 10% discount?
The discount is checked on every save, so counter staff can't even change a phone number.
- **Example:** give Hill Roofing 15%, and CTR1 gets "Discounts over 10% need a manager." when changing the phone number.
- **Where:** `CustomerEdit.aspx.vb:68-71`
- **Suggestion:** check it only when the discount is changed.
- **Tests that would change:** `CustomerRecords.Counter_staff_cannot_save_a_customer_who_already_has_a_bigger_discount`
- **Decision (2026-12-29):** use the suggestion. The discount is only checked when it's changed.

### 28. Should there be a limit on the start date?
A rental can start in the past or far in the future. Stock leaves on the day it's written either way.
- **Example:** today a rental can be written for 10/1 to 10/5/2026. It's 14 days late as soon as it's saved.
- **Where:** `RentalNew.aspx.vb:52-63`
- **Suggestion:** warn when the start isn't today, and don't block it.
- **Tests that would change:** `NewRentals.The_start_date_can_be_in_the_past`
- **Decision (2026-12-29):** use the suggestion. A warning shows on the confirm page, and the rental can still be created.

### 29. Should two pieces of equipment be allowed the same code?
Nothing stops it.
- **Example:** new equipment can be saved as AL-100, which is already the Scissor Lift.
- **Where:** `EquipmentEdit.aspx.vb:45-52`, `Database/01_tables.sql:56`
- **Suggestion:** refuse a code that's already used.
- **Tests that would change:** none
- **Decision (2026-12-29):** use the suggestion. A code that's already used is refused. New test: `EquipmentAndStock.Two_pieces_of_equipment_with_the_same_code`.

### 30. Should equipment that's already back be stuck until the whole rental is closed?
Equipment can't be deactivated while it's on any open rental, even if that item is back.
- **Example:** the Concrete Mixer on R-2048 comes back but the saw doesn't. The mixer still can't be deactivated.
- **Where:** `Database/05_procs_equipment.sql:50-62`
- **Suggestion:** look only at items still out. This needs a stored procedure change.
- **Tests that would change:** none
- **Decision (2026-12-29):** keep for now. On the list for after the switch.
