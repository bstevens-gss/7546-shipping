# CPS pick list handoff

Central Plains Steel. Two pieces: the custom Pick List MRP, and the printed pick list by load.

## Lot rule

`PickListMRP_CPS.g2u` rewrites `LOAD_PLAN_ITEMS`. It does not start `Picklist_MRP.exe`, and it does not change `PickListMRP_UDF.g2u`. Load numbers and the picker stay on `LOAD_PLAN`. Running it again replaces the lot rows for the lines it touches.

A line is allocated when an item-master row for that part and location has allocation type `S` and the allocated-to value matches the sales order line. Global Shop stores that value in the lot, the heat, or the serial. Which one is the inventory option "On Allocated Parts, Store Allocated To Field in" (`OP_HEADER` 401187: 1 lot, 2 heat, 3 serial). The value is the order number, seven digits, a dash, and the line number, three digits. Line 10 on the order is line 001. Order 3168 line 10 is `0003168-001`.

- Stock allocated to the line: the pick list shows only those lot, bin, heat, and serial rows.
- Nothing allocated to the line: the pick list shows free on-hand rows for that part and location, including rows past the open quantity. Any allocated stock stays off the list. That is stock Global Shop has reserved to a sales order, work order, customer, user, staged shipment, purchase, or consignment, and any row marked allocated. Bins that start with O stay on the list. There is no E-bin walk order.
- A partly allocated line does not also list free stock.

## Ready to pick

The line has to be ready to pick and not marked picked.

- Ready to pick is `PCKLST_DISP_FLAG = 1`. Not picked is `PICKED <> 1`. Those lines are rewritten.
- `PICKED = 1` clears that line's `LOAD_PLAN_ITEMS` rows and writes nothing back.
- A line that is not ready and not picked is left as it is.
- Purchase-order load lines (a suffix that is not a number) are left as they are.

## How the click chooses the script

Pick List MRP reads the company groups with `GetAllUserGroups`. The person running it does not have to be in the group. Groups set up for all companies are not in that list. The Group ID is 8 characters, so the ID is `7546_CPS`. The description is `7546_PickListMRP_CPS`. The characters after `7546_` in the description, up to 15, are the script name, then `.g2u`, in the GAS folder. That starts `PickListMRP_CPS.g2u`. Delete that group and the click keeps the launch it has today. Keep one `7546_` group so a second name does not take the first slot. `PickListMRPCPS.dll` has to sit beside `PickListMRP_CPS.g2u`.

## How the pick list pages

The load tab, with Shipping Dashboard Pick List (report 95) selected, prints `Busint\Custom\ShippingDashPicklist_Load_CPS.rpt` when that group is `7546_CPS`. It goes to the printer, the same as report 95 does today. Any other company still prints report 95, which is `ShippingDashPicklist_Load.rpt`. That file was not replaced.

The print passes the load on the selected row. One load's orders share the page when they fit, because the sales order section does not start a new page. The next load is a separate print. Selecting several loads does not print all of them.

The shipping comment is `V_ORDER_HF_TEXT.TEXT` for the sales order. The report shows it and does not change it. The comment can grow. Lot rows still come from `LOAD_PLAN_ITEMS`.

## What was checked

The lot rule was checked in `src/CpsMrp.Tests`: an allocated line, an unallocated line past the open quantity, a partly allocated line, a picked line cleared, and a line that is not ready. The CPS report file was opened and checked for the shipping comment, the load filter, and no page break on the sales order. The script was not run against a live company, because that replaces lot rows.
