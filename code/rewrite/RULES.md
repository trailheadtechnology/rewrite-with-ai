# Business rules in the old app

This lists what the old RentalTrack app does, not what it should do. Anything that looks doubtful is also in QUESTIONS.md.

How to read it:

- Pages are in `code/legacy/RentalTrack.Web`. SQL files are in `code/legacy/Database`. Numbers after the colon are line numbers.
- **Main** is where the rule does its work. **Also** is every other place the same rule appears, including copies that could drift apart.
- **Sure** is how sure I am about what the code does: High, Medium or Low. The tests in `code/tests` run most of these in the old app. No test disagreed with a rule.
- "Counter staff" is role C. "Manager" means role M or A, unless it says admin only.
- SQL short names: `01` tables, `02` triggers, `03` rentals, `04` customers, `05` equipment, `06` returns, `07` billing, `08` reports and admin, `09` jobs, `10` sample data.

## Sign-in, roles and dates

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| A1 | You sign in with an employee code only. There is no password. Upper or lower case both work, because the database ignores case. | `Login.aspx.vb:5-9`, `08:75-81` | | High |
| A2 | Inactive employees can't sign in. The message is the same as for a wrong code. | `08:80` | | High |
| A3 | Role, name and branch are read once at sign-in. If an admin changes or deactivates someone, it takes effect the next time they sign in. | `Login.aspx.vb:10-18` | `Classes/UserInfo.vb:1-15` | High |
| A4 | Managers are roles M and A. | `Classes/UserInfo.vb:10-14` | | High |
| A5 | Settings and Employees are for admins only. Others are sent to Home. | `Settings.aspx.vb:5`, `Employees.aspx.vb:7` | Menu: `Site.Master.vb:8` | High |
| A6 | Revenue and Aging are for managers. Counter staff are sent to Home. | `rptRevenue.aspx.vb:8`, `rptAging.aspx.vb:7` | Menu: `Site.Master.vb:9`. The Open A/R box on Home: `Default.aspx.vb:19` | High |
| A7 | Categories and rates, and Adjust inventory, are for managers. Counter staff are sent to Equipment. | `Categories.aspx.vb:5`, `InventoryAdjust.aspx.vb:5` | Links: `EquipmentList.aspx.vb:21` | High |
| A8 | Credit memos are for managers. Counter staff are sent back to the invoice. | `CreditMemo.aspx.vb:6` | Link: `InvoiceView.aspx.vb:38` | High |
| A9 | Every page needs a sign-in. After signing in you go back to the page you asked for, but only if it's on this site. | `Classes/BasePage.vb:4-9`, `Login.aspx.vb:19-24` | Confirm, Damage and Invoice Print check for themselves and send you Home afterward instead: `RentalConfirm.aspx.vb:7`, `DamageCharge.aspx.vb:5`, `InvoicePrint.aspx.vb:7` | High |
| A10 | You're signed out after 60 minutes without activity. | `Web.config:14` | | High |
| A11 | "Today" is the BusinessDate setting, not the clock. If the setting is missing, it's the server's date. | `01:252-258` | `Classes/Globals.vb:3-5`, and `fnBizDate()` throughout the SQL | High |
| A12 | The app remembers some things for each signed-in user: last branch on Home, last customer, last customer name search, last tab on Rentals, and the report dates and branch. | `Global.asax.vb:4-7` | `Default.aspx.vb:7,31`, `CustomerEdit.aspx.vb:47`, `CustomerSearch.aspx.vb:6,17,33`, `Rentals.aspx.vb:16,43`, `Classes/ReportFilter.vb:7-16`, `PaymentEntry.aspx.vb:12,29`, `RentalNew.aspx.vb:26,69` | High |
| A13 | The rental and invoice being worked on are also remembered per user, not per browser tab. Two rentals open in two tabs share one memory, so a button in the first tab acts on the rental opened last. | `RentalView.aspx.vb:5` | `RentalReturn.aspx.vb:17,66,91`, `RentalExtend.aspx.vb:30`, `DamageCharge.aspx.vb:54`, `InvoiceView.aspx.vb:5`, `CreditMemo.aspx.vb:25`, `Maintenance.aspx.vb:25,37`, `EquipmentEdit.aspx.vb:6` | High |
| A14 | Pressing Enter in a box clicks the first button on the page. In the new contact, new note and transfer boxes it clicks the button next to them instead. | `CustomerEdit.aspx:30`, `:36`, `InventoryAdjust.aspx:18` | Every page with a button, because the browser does it | High. Found in stage 3 |
| A15 | Text with `<` followed by a letter, such as `<long>`, is refused with a server error page. | Built in to ASP.NET, and on because no page turns it off | Every page with a box | High. Found in stage 2 |

## Writing a rental

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| R1 | A rental needs a customer, two valid dates, and a due date after the start date. | `RentalNew.aspx.vb:48-59` | | High |
| R2 | A new rental can't be longer than MaxRentalDays (90). Exactly 90 is allowed. This applies to managers too. | `RentalNew.aspx.vb:60-63` | Extending has a different rule, see E3 | High |
| R3 | The start date isn't checked against today. It can be in the past or the future. Stock leaves as soon as the rental is saved either way. | `RentalNew.aspx.vb:52-63` | `02:19-34` | High |
| R4 | Counter staff can't write a rental for a customer on hold. Managers can. It's checked on the first step only. | `RentalNew.aspx.vb:64-68` | | High |
| R5 | The new rental starts with today, tomorrow, the user's branch and the last customer looked at. | `RentalNew.aspx.vb:23-28` | | High |
| R6 | Changing the branch when you go back to step 1 empties the equipment list. Changing dates or customer keeps it. | `RentalNew.aspx.vb:73` | | High |
| R7 | You can't add more than the branch has on hand, counting what's already on this rental. The same item added twice becomes one line. | `RentalNewItems.aspx.vb:51-85` | Checked again when saving: `RentalConfirm.aspx.vb:55-60`. On hand: `03:109-116` | High |
| R8 | Only active equipment is offered. Items with none on hand are still in the list. | `05:18-27` | | High |
| R9 | **Price.** Under 7 days: days times the daily rate, but never more than the weekly rate. From 7 days: full weeks times the weekly rate, plus extra days times the daily rate. The extra days aren't capped, so 13 days costs more than 14. Then times quantity. | `RentalConfirm.aspx.vb:12-19` (this is what gets saved) | `RentalNewItems.aspx.vb:29-44` (step 2), `03:127-148` (after an extension). All three give the same answer | High |
| R10 | Rates are copied onto the rental when the item is added. Later rate changes don't affect it. | `RentalNewItems.aspx.vb:74-81`, `03:85-92` | | High |
| R11 | **Credit.** Counter staff can't save a rental if credit used plus the new rental is over the limit. Exactly at the limit is allowed. Managers aren't stopped and aren't warned. | `RentalConfirm.aspx.vb:50-54` | Shown on step 1: `RentalNew.aspx.vb:34-40` | High |
| R12 | Credit used is the unpaid balance of open invoices, plus rental, late fee and damage on rentals that are open or returned but not invoiced. Tax and discount on those rentals aren't counted. | `03:117-126` | The customer page balance counts invoices only: `04:51-58` | High |
| R13 | Saving a rental takes the quantity off the branch's stock on hand and writes a "Rental out" log line. The database does this in a trigger. | `02:19-34` | | High |
| R14 | Rentals are numbered R- and the next number. Blank PO and notes are stored as empty (null). | `03:79-82`, `RentalConfirm.aspx.vb:62-64` | Numbers: `03:3-9` | High |
| R15 | The trigger only looks at one row, so rental items have to be inserted or returned one at a time. | `02:11-13` | Cancel uses a loop because of this: `03:171-181` | High |

## Changing a rental

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| E1 | Return, Extend and Cancel are for open rentals. Damage is for open or returned. Invoice is for returned. | `RentalView.aspx.vb:55-61` | On page load: `RentalReturn.aspx.vb:11`, `RentalExtend.aspx.vb:8`, `DamageCharge.aspx.vb:9`, `InvoiceCreate.aspx.vb:23,75` | High |
| E2 | The new due date must be after the current one. | `RentalExtend.aspx.vb:22-25` | | High |
| E3 | Counter staff can't extend a rental past MaxRentalDays counted from the start date. Exactly 90 is allowed. Managers can go past it. | `RentalExtend.aspx.vb:26-29` | New rentals: R2 | High |
| E4 | Extending prices the whole rental again from the start date to the new due date, using R9 and the rental's own rates. It uses the full quantity, even for items already returned. | `03:149-159`, `03:127-148` | | High |
| E5 | Extending has no credit or hold check. An overdue rental can be extended, which removes the late days. | `RentalExtend.aspx.vb:16-33` | | High |
| E6 | A rental can be cancelled only if nothing has come back. Anyone can do it, even when it's overdue. | `RentalView.aspx.vb:83-92` | | High |
| E7 | Cancelling puts all the stock back, sets the rental amount to 0 and the status to Cancelled. Line amounts and damage charges stay as they were. | `03:167-183` | | High |
| E8 | PO and notes can be changed on a rental in any status, by anyone. Notes are cut at 500 characters. | `RentalView.aspx.vb:94-104` | | High |
| E9 | An open rental is late when its due date is before today. | `RentalView.aspx.vb:29-31` | `Rentals.aspx.vb:61`, `Default.aspx.vb:54`, `03:64`, `08:11`, `08:37` | High |

## Returns and late fees

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| L1 | The return date must be from the start date up to today, both included. It starts as today. | `RentalReturn.aspx.vb:47-58`, `:16` | | High |
| L2 | **Late fee.** Days late are calendar days from the due date to the return date. One day is free. The fee is (days late - 1) x daily rate x the category's late fee percent x quantity returned. | `RentalReturn.aspx.vb:28-35`, `:5` | Estimate on the Overdue report: `rptOverdue.aspx.vb:28-31`. Sample data: `10:182-183` | High |
| L3 | **Late fee rounding.** The fee for each line is rounded to the cent, and an exact half cent goes to the even cent. So 10.005 becomes 10.00, and 3.335 becomes 3.34. Everywhere else in the app a half cent goes up. | `RentalReturn.aspx.vb:34` | `rptOverdue.aspx.vb:30` does the same. The sample data rounds half up: `10:183` | High |
| L4 | The daily rate is the one on the rental. The late fee percent is the category's percent today, so changing it affects rentals already out. | `06:7-13`, `03:97-100` | `08:30-36` | High |
| L5 | The quantity returned must be from 1 to the quantity out, for each checked line. At least one line has to be checked. Nothing is saved if any line is wrong. | `RentalReturn.aspx.vb:70-82` | Recalculate: `:114-125` | High |
| L6 | Part of a rental can come back. Late fees add up across returns. The rental stays open until everything is back, then it's Returned with that last return date. | `06:15-33` | | High |
| L7 | Returning adds the quantity to stock on hand at the rental's branch and writes a "Rental return" log line. | `02:23-34` | | High |
| L8 | Coming back early doesn't lower the rental amount. Coming back late adds only the late fee, not extra rental days. | `06:22-33` | | High |
| L9 | The quantity out is read when the page opens and isn't checked again on saving. If two people return the same rental at once, both count. | `RentalReturn.aspx.vb:17,72,84-90` | `06:15-21` has no check | High |
| L10 | A manager can waive the late fee on a returned rental that has one. It sets all late fees on the rental to 0 and adds a customer note with the amount. | `RentalView.aspx.vb:60,77-81`, `06:40-50` | | High |

## Damage

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| D1 | The customer pays the repair cost plus 15%, rounded to the cent with half cents going up. | `DamageCharge.aspx.vb:53` | Preview: `:43`. Sample data: `10:196` | High |
| D2 | A charge can't be more than the replacement value of one unit. The database lowers it without a message, and the Calculate preview doesn't show the lower amount. | `06:67-70` | | High |
| D3 | The limit is for each charge. Two charges on the same item can add up to more. | `06:62-74` | | High |
| D4 | The repair cost must be more than 0. | `DamageCharge.aspx.vb:48-51` | Calculate accepts 0 and less: `:41-46` | High |
| D5 | Choosing a type fills in its default cost. Total loss has a default of 0, so a cost has to be typed. | `DamageCharge.aspx.vb:26-30` | `10:47-53` | High |
| D6 | The rental's damage total is the sum of its charges, and is updated on every add and delete. Anyone can delete a charge. | `06:55-61`, `06:85-93` | | High |

## Invoices

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| I1 | Only a returned rental can be invoiced. The status is checked again when you click Create. | `InvoiceCreate.aspx.vb:23-26,75-78` | List: `07:34-40` | High |
| I2 | There's one line for each item, one for each item with a late fee, and one for each damage charge. | `InvoiceCreate.aspx.vb:35-46` | Sample data uses one "Late fee" line and one "Damage charges" line instead: `10:219-221` | High |
| I3 | The lines are the ones from the preview. Changes made to the rental after the preview opened aren't picked up. | `InvoiceCreate.aspx.vb:47,71,80-82` | | High |
| I4 | **Discount** is the customer's percent off the rental amount only, not late fees or damage. It's rounded half up. It's the percent on the day of the invoice. | `07:100` (saved) | Preview: `InvoiceCreate.aspx.vb:52` | High |
| I5 | **Tax** is on rental less discount plus late fees. Damage isn't taxed. It's rounded half up. | `07:101` (saved) | Preview: `InvoiceCreate.aspx.vb:53` | High |
| I6 | The tax rate is for the state of the rental's branch, using the latest rate in effect on the invoice date. Tax-exempt customers pay none. No rate for the state means no tax. | `07:91-98` (saved) | Preview: `07:41-52`, `InvoiceCreate.aspx.vb:49-51` | High |
| I7 | Total is rental, less discount, plus late fees, damage and tax. | `07:103-104` | Preview: `InvoiceCreate.aspx.vb:63`, print: `InvoicePrint.aspx:25-29` | High |
| I8 | The invoice is dated today and due TermsDays (30) later. It's numbered INV- and the next number. The rental becomes Invoiced. | `07:53-66` | | High |
| I9 | A manager can void an open invoice with nothing paid or credited. The rental goes back to Returned and can be invoiced again with a new number. | `InvoiceView.aspx.vb:39,59-66`, `07:112-126` | | High |
| I10 | A manager can change the due date on any invoice, even a paid or void one. There's no limit on the date. | `InvoiceView.aspx.vb:40,48-57`, `07:127-131` | | High |
| I11 | The first time an invoice is opened for printing, today is saved as its print date. | `InvoicePrint.aspx.vb:17`, `07:132-136` | | High |
| I12 | The invoice page labels the discount with the customer's percent today, which may not be the percent that was used. | `InvoiceView.aspx.vb:27`, `07:20` | | High |
| I13 | The printed invoice doesn't say when it's void. | `InvoicePrint.aspx:14-30` | | High |
| I14 | The To Invoice box on Home follows the branch, but the list it opens shows every branch. | `08:12`, `07:34-40` | | High |

## Payments and credits

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| P1 | Each payment must be more than 0 and no more than the balance shown. One posting can pay several invoices. Nothing is saved if any amount is wrong. | `PaymentEntry.aspx.vb:33-61` | | High |
| P2 | The balance checked is the one from when the page loaded, so two people can pay the same invoice twice. | `PaymentEntry.aspx.vb:21,44-45` | Credit memos do the same: `CreditMemo.aspx.vb:11,17` | High |
| P3 | Amounts aren't rounded. A payment of 10.005 is stored as 10.005. | `PaymentEntry.aspx.vb:59`, `01:223` | Credit memo: `CreditMemo.aspx.vb:25`, damage cost: `DamageCharge.aspx.vb:52` | High |
| P4 | Amount paid is all payments plus all credits. The invoice is Paid when that reaches the total, and otherwise Open. | `07:143-152` | | High |
| P5 | A manager can reverse a payment. It's deleted, and the invoice is open again if there's a balance. | `InvoiceView.aspx.vb:43,68-71`, `07:172-180` | | High |
| P6 | A credit memo must be more than 0 and no more than the balance, and needs a reason. It's for open invoices only. | `CreditMemo.aspx.vb:9,17-24` | | High |
| P7 | Credits are numbered CM- and the next number. There's no way to undo one. | `07:181-191` | | High |
| P8 | Paying doesn't take a customer off hold. A manager does that by hand. | `07:153-159` | `04:46-50` | High |
| P9 | The Payments page opens on the customer from the link, or the last customer looked at, or the first by name. | `PaymentEntry.aspx.vb:10-14` | | High |

## Customers

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| C1 | A customer needs a name. | `CustomerEdit.aspx:7` | | High |
| C2 | Credit limit and discount must be numbers. The limit can be negative. | `CustomerEdit.aspx.vb:60-63` | | High |
| C3 | The discount can be 0 to 25. Over 10 needs a manager. Exactly 10 and exactly 25 are allowed. | `CustomerEdit.aspx.vb:64-71` | | High |
| C4 | Because C3 runs on every save, counter staff can't change anything for a customer whose discount is already over 10. | `CustomerEdit.aspx.vb:68-71` | | High |
| C5 | Anyone can change the credit limit and the tax-exempt box. | `CustomerEdit.aspx.vb:59-81` | | High |
| C6 | New customers are active, get number C and the next number, and start with a limit of 5000 and no discount. State is stored in capitals. | `04:26-36`, `CustomerEdit.aspx:12-13` | `CustomerEdit.aspx.vb:73,76` | High |
| C7 | A manager can put a customer on hold or release them. | `CustomerEdit.aspx.vb:25,83-86`, `04:46-50` | The nightly job also puts on hold: J3 | High |
| C8 | Only one contact can be primary. Making a new one primary clears the old one. Deleting the primary leaves none. | `04:64-81` | | High |
| C9 | A contact needs a name, and a note needs text. | `CustomerEdit.aspx.vb:89,103` | | High |
| C10 | Balance is the total unpaid on open invoices. Past due is the part with a due date before today. | `04:51-58` | Aging uses the same test: `08:46-49` | High |
| C11 | The customer page shows the last 20 rentals. | `03:199-207` | | High |
| C12 | The statement starts 3 months back. It shows the balance before the first date, then invoices, payments and credits in date order. Void invoices are left out. | `CustStatement.aspx.vb:7-30`, `07:197-215` | | High |

## Equipment, stock and shop

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| S1 | Only managers can add or change equipment. Counter staff see it read only. | `EquipmentEdit.aspx.vb:68-78` | Links: `EquipmentList.aspx.vb:20-21` | High |
| S2 | Code and description are required. Rates and replacement value must be numbers. Negative numbers and repeated codes are allowed. | `EquipmentEdit.aspx.vb:45-52` | No unique key: `01:56` | High |
| S3 | New equipment takes the category's rates, and starts with 0 stock at every branch. | `EquipmentEdit.aspx.vb:37-42,56-58` | | High |
| S4 | Equipment on any open rental can't be deactivated, even if that item is already back. | `05:50-62`, `EquipmentList.aspx.vb:41-45` | | High |
| S5 | Inactive equipment can't be rented, adjusted or sent to the shop, and isn't in Utilization. | `05:25` | `InventoryAdjust.aspx.vb:7`, `Maintenance.aspx:25`, `rptUtilization.aspx:22`, `05:14` | High |
| S6 | A category can't be deleted while it has equipment, active or not. | `05:83-94` | | High |
| S7 | "Apply rates to equipment" copies the category's rates to all its active equipment. | `05:95-101` | | High |
| S8 | The late fee percent is typed as 5 and stored as 0.05. | `Categories.aspx.vb:34,56` | Shown times 100: `Categories.aspx:11-12` | High |
| S9 | A new category needs a name and numbers. When editing, the name can be left blank. | `Categories.aspx.vb:30-34,52-55` | | High |
| S10 | A stock change can't be 0, needs a reason, and can't take on hand below 0. It changes owned and on hand together. | `InventoryAdjust.aspx.vb:34-47`, `05:115-123` | | High |
| S11 | A transfer needs 1 or more, two different branches, and enough on hand. It moves owned and on hand, and writes two log lines. | `InventoryAdjust.aspx.vb:49-62`, `05:124-136` | | High |
| S12 | Sending to the shop needs a quantity, the work, and enough on hand at that branch. It lowers on hand, not owned. Anyone can do it. | `Maintenance.aspx.vb:43-56`, `05:160-167` | | High |
| S13 | Closing a shop order needs a cost of 0 or more. The stock comes back. Closing it twice does nothing the second time. | `Maintenance.aspx.vb:32-41`, `05:168-178` | | High |

## Lists, home and reports

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| H1 | Home counts open, overdue, to invoice and in shop for the chosen branch. Open A/R is always all branches. | `08:3-15` | | High |
| H2 | Home lists open rentals due by tomorrow. Days late is blank until it's 1 or more. | `03:59-70`, `Default.aspx.vb:52-60` | | High |
| H3 | Find on Home: text starting with R- goes to that exact rental. Anything else looks in customer names, or for an exact PO. It shows the newest 25. | `Default.aspx.vb:35-50`, `03:44-58` | | High |
| H4 | The Rentals list opens on Open. Open rentals come first by due date, then the rest from newest. The search is any part of the customer name, or the start of the number. | `Rentals.aspx.vb:10,24-39`, `03:10-30` | Invoices: `07:3-15`, newest 200 | High |
| H5 | Aging uses days past the due date: 0 or less is Current, then 1-30, 31-60 and over 60. | `08:41-55` | Detail: `08:56-61` | High |
| H6 | Aging "as of" a past date still uses today's balances. It only changes the buckets. | `08:41-55` | | High |
| H7 | The Overdue report estimates the late fee for what's still out, with L2 and L3. | `rptOverdue.aspx.vb:25-37`, `08:25-40` | | High |
| H8 | Rentals Out shows the quantity still out, but the full line amount even if part is back. | `rptRentalsOut.aspx.vb:15-20` | | High |
| H9 | Revenue is by invoice month, without void invoices, for the branch of the rental. It starts as this month so far. | `rptRevenue.aspx.vb:39-43`, `Classes/ReportFilter.vb:11-12` | | High |
| H10 | The three reports with a branch share one saved branch. A branch in the link from Home isn't saved. | `rptOverdue.aspx.vb:9,21`, `rptRentalsOut.aspx.vb:9,29`, `rptRevenue.aspx.vb:14,28` | | High |
| H11 | Utilization is (owned - on hand) / owned, all branches, so items in the shop count as used. 75% or more is highlighted. | `rptUtilization.aspx:11-12`, `rptUtilization.aspx.vb:8` | | High |
| H12 | "Rentals, 90 days" counts lines on rentals that started in the last 90 days and weren't cancelled. | `rptUtilization.aspx:18-19` | | High |

## Admin and nightly job

| # | Rule | Main | Also | Sure |
|---|---|---|---|---|
| J1 | Settings: the business date must be a date and is stored as yyyy-mm-dd. The rest must be numbers, except the company name. Negative numbers and decimals are accepted. | `Settings.aspx.vb:24-42` | TermsDays and HoldAfterDays are read as whole numbers: `07:58`, `09:15` | High |
| J2 | Employees need a code, first and last name. The code is stored in capitals and can't repeat. | `Employees.aspx.vb:39-49`, `01:31` | | High |
| J3 | The nightly job runs in this order: check stock, move the business date forward a day, put past due customers on hold, clear old logs. It stops at the first failure. | `../Jobs/nightly.cmd:7-11` | | High |
| J4 | An active customer goes on hold when an open invoice is more than HoldAfterDays (90) past due, using the new business date. Exactly 90 isn't enough. | `09:11-21` | Terms: I8 | High |
| J5 | The stock check logs any item where on hand isn't owned less rented out less in the shop. It doesn't fix anything. | `09:22-36` | | High |
| J6 | Stock log and job log entries more than 2 years old are deleted. | `09:37-45` | | High |

## Things in the code that nothing uses

- The `PageSize` setting in `Web.config:5`. The Rentals page has its own 20: `Rentals.aspx:19`.
- `usp_CustContact_Save` can change a contact (`04:73-75`), but no page does.
- `Session("LastSearch")` is saved at `Default.aspx.vb:38` and never read.
