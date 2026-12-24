USE RentalTrack
GO
SET NOCOUNT ON
INSERT INTO AppSettings VALUES ('BusinessDate', '2024-10-01')
INSERT INTO AppSettings VALUES ('TermsDays', '30')
INSERT INTO AppSettings VALUES ('HoldAfterDays', '90')
INSERT INTO AppSettings VALUES ('CompanyName', 'RentalTrack Equipment Co.')
INSERT INTO AppSettings VALUES ('MaxRentalDays', '90')

INSERT INTO NextNumbers VALUES ('RENTAL', 1001)
INSERT INTO NextNumbers VALUES ('INVOICE', 5001)
INSERT INTO NextNumbers VALUES ('CREDITMEMO', 101)
INSERT INTO NextNumbers VALUES ('CUSTOMER', 161)

INSERT INTO RentalStatus VALUES ('O', 'Open')
INSERT INTO RentalStatus VALUES ('R', 'Returned')
INSERT INTO RentalStatus VALUES ('I', 'Invoiced')
INSERT INTO RentalStatus VALUES ('C', 'Cancelled')

INSERT INTO Branches VALUES ('Main Yard', '100 Depot Rd', 'Fairmont', 'MI', '555-0100')
INSERT INTO Branches VALUES ('East', '2200 Canal St', 'Millbrook', 'OH', '555-0120')
INSERT INTO Branches VALUES ('South', '18 Quarry Ln', 'Ashford', 'IN', '555-0140')

INSERT INTO TaxRates (StateCd, RatePct, EffDate) VALUES ('MI', 0.0600, '2010-01-01')
INSERT INTO TaxRates (StateCd, RatePct, EffDate) VALUES ('OH', 0.0700, '2010-01-01')
INSERT INTO TaxRates (StateCd, RatePct, EffDate) VALUES ('OH', 0.0725, '2025-07-01')
INSERT INTO TaxRates (StateCd, RatePct, EffDate) VALUES ('IN', 0.0700, '2010-01-01')

INSERT INTO Employees VALUES ('ADMIN', 'Dana',   'Whitlock', 1, 'A', 1)
INSERT INTO Employees VALUES ('MGR1',  'Marcus', 'Oyelaran', 1, 'M', 1)
INSERT INTO Employees VALUES ('MGR2',  'Helen',  'Brandt',   2, 'M', 1)
INSERT INTO Employees VALUES ('CTR1',  'Luis',   'Ferrante', 1, 'C', 1)
INSERT INTO Employees VALUES ('CTR2',  'Priti',  'Nandakar', 1, 'C', 1)
INSERT INTO Employees VALUES ('CTR3',  'Owen',   'Tasker',   2, 'C', 1)
INSERT INTO Employees VALUES ('CTR4',  'Mei',    'Halloran', 3, 'C', 1)
INSERT INTO Employees VALUES ('OLD1',  'Walt',   'Kessing',  1, 'C', 0)

INSERT INTO EquipmentCategories VALUES ('Aerial Lifts',   145.00,  580.00, 0.0500)
INSERT INTO EquipmentCategories VALUES ('Earthmoving',    310.00, 1240.00, 0.1000)
INSERT INTO EquipmentCategories VALUES ('Compaction',      66.70,  266.80, 0.0500)
INSERT INTO EquipmentCategories VALUES ('Power',           90.00,  360.00, 0.0500)
INSERT INTO EquipmentCategories VALUES ('Trenching',      180.00,  720.00, 0.1000)
INSERT INTO EquipmentCategories VALUES ('Concrete',        75.00,  300.00, 0.0500)
INSERT INTO EquipmentCategories VALUES ('Pumps',           60.00,  240.00, 0.0500)
INSERT INTO EquipmentCategories VALUES ('Light Towers',   100.00,  400.00, 0.0500)

INSERT INTO DamageTypes VALUES ('Bent frame', 450.00)
INSERT INTO DamageTypes VALUES ('Broken control panel', 380.00)
INSERT INTO DamageTypes VALUES ('Cracked housing', 120.00)
INSERT INTO DamageTypes VALUES ('Flat or cut tire', 95.00)
INSERT INTO DamageTypes VALUES ('Hydraulic leak', 260.00)
INSERT INTO DamageTypes VALUES ('Lost key', 25.00)
INSERT INTO DamageTypes VALUES ('Total loss', 0.00)
GO
INSERT INTO Equipment (EquipCode, Descr, CategoryID, DailyRate, WeeklyRate, ReplacementValue, IsActive, DateAdded) VALUES
('AL-100', 'Scissor Lift',            1, 145.00,  580.00, 14500, 1, '2016-03-01'),
('AL-110', 'Scissor Lift 32 ft',      1, 190.00,  760.00, 21000, 1, '2018-05-14'),
('AL-200', 'Boom Lift 45 ft',         1, 285.00, 1140.00, 48000, 1, '2017-02-20'),
('AL-300', 'Push-Around Lift',        1,  95.00,  380.00,  8200, 1, '2019-08-05'),
('EM-100', 'Excavator',               2, 310.00, 1240.00, 62000, 1, '2015-04-11'),
('EM-110', 'Mini Excavator',          2, 220.00,  880.00, 34000, 1, '2016-06-30'),
('EM-200', 'Skid Steer',              2, 240.00,  960.00, 38500, 1, '2014-09-17'),
('EM-300', 'Backhoe Loader',          2, 295.00, 1180.00, 71000, 1, '2013-03-25'),
('CP-100', 'Compactor',               3,  66.70,  266.80,  2400, 1, '2012-07-02'),
('CP-110', 'Jumping Jack Rammer',     3,  70.00,  280.00,  2900, 1, '2015-10-19'),
('CP-200', 'Smooth Drum Roller',      3, 260.00, 1040.00, 44000, 1, '2017-11-08'),
('PW-100', 'Generator',               4,  90.00,  360.00,  5200, 1, '2011-01-15'),
('PW-110', 'Generator 25 kW',         4, 165.00,  660.00, 18500, 1, '2016-12-01'),
('PW-200', 'Air Compressor',          4, 110.00,  440.00, 12800, 1, '2014-05-22'),
('TR-100', 'Trencher',                5, 180.00,  720.00, 16500, 1, '2013-08-09'),
('TR-110', 'Ride-On Trencher',        5, 340.00, 1360.00, 52000, 1, '2018-04-03'),
('CN-100', 'Concrete Mixer',          6,  75.00,  300.00,  2600, 1, '2010-02-26'),
('CN-110', 'Concrete Saw',            6,  85.00,  340.00,  1900, 1, '2012-09-13'),
('CN-200', 'Power Trowel',            6,  80.00,  320.00,  2300, 1, '2015-06-18'),
('PM-100', 'Trash Pump 3 in',         7,  60.00,  240.00,  1700, 1, '2011-10-04'),
('PM-110', 'Submersible Pump',        7,  40.00,  160.00,   650, 1, '2013-12-12'),
('PM-200', 'Trash Pump 6 in',         7, 150.00,  600.00, 11200, 1, '2017-07-27'),
('LT-100', 'Light Tower',             8, 100.00,  400.00,  9800, 1, '2014-11-20'),
('LT-110', 'LED Light Tower',         8, 120.00,  480.00, 13400, 1, '2020-01-06')

INSERT INTO InventoryStock (EquipmentID, BranchID, QtyOwned, QtyOnHand)
SELECT e.EquipmentID, b.BranchID, 5 + (e.EquipmentID * 3 + b.BranchID * 5) % 6, 5 + (e.EquipmentID * 3 + b.BranchID * 5) % 6
FROM Equipment e CROSS JOIN Branches b
ORDER BY e.EquipmentID, b.BranchID
GO
-- customers
DECLARE @a TABLE (n int, v varchar(30))
DECLARE @t TABLE (n int, v varchar(30))
INSERT INTO @a VALUES (0,'Birchmont'),(1,'Copper Ridge'),(2,'Tallgrass'),(3,'Ironwood'),(4,'Marlow'),(5,'Quarry Hill'),(6,'Stillwater'),(7,'Fenwick'),(8,'Larkspur'),(9,'Oxbow'),(10,'Redfield')
INSERT INTO @t VALUES (0,'Masonry'),(1,'Excavating'),(2,'Builders'),(3,'Landscaping'),(4,'Electric')
DECLARE @i int, @nm varchar(80), @c varchar(30), @s char(2)
SET @i = 1
WHILE @i <= 60
BEGIN
    IF @i = 1 SET @nm = 'Hill Roofing'
    ELSE IF @i = 2 SET @nm = 'Lake Builders'
    ELSE IF @i = 3 SET @nm = 'Ada Paving'
    ELSE IF @i = 4 SET @nm = 'Northside Co.'
    ELSE IF @i = 5 SET @nm = 'Pine Homes'
    ELSE SELECT @nm = a.v + ' ' + t.v FROM @a a, @t t WHERE a.n = (@i - 6) % 11 AND t.n = (@i - 6) % 5
    SET @c = CASE @i % 3 WHEN 0 THEN 'Ashford' WHEN 1 THEN 'Fairmont' ELSE 'Millbrook' END
    SET @s = CASE @i % 3 WHEN 0 THEN 'IN' WHEN 1 THEN 'MI' ELSE 'OH' END
    INSERT INTO Customers (CustNo, CustName, Addr1, City, State, Zip, Phone, Email, CreditLimit, TaxExempt, DiscountPct, StatusCd, CreatedDate)
    VALUES ('C' + CONVERT(varchar(5), 100 + @i), @nm, CONVERT(varchar(5), 100 + @i * 37) + ' ' + CASE @i % 4 WHEN 0 THEN 'Mill St' WHEN 1 THEN 'Commerce Dr' WHEN 2 THEN 'Station Rd' ELSE 'Harbor Ave' END,
        @c, @s, '00' + CONVERT(varchar(5), 100 + @i), '555-01' + RIGHT('0' + CONVERT(varchar(3), @i), 2),
        'office' + CONVERT(varchar(5), @i) + '@example.com',
        CASE WHEN @i % 5 = 0 THEN 25000 WHEN @i % 3 = 0 THEN 10000 ELSE 15000 END,
        CASE WHEN @i % 12 = 0 THEN 1 ELSE 0 END,
        CASE WHEN @i % 10 = 0 THEN 10 WHEN @i % 7 = 0 THEN 5 ELSE 0 END, 'A', DATEADD(day, @i * 61, '2008-01-15'))
    INSERT INTO CustomerContacts (CustomerID, ContactName, Phone, Email, IsPrimary)
    VALUES (@i, CASE @i % 6 WHEN 0 THEN 'Pat ' WHEN 1 THEN 'Jordan ' WHEN 2 THEN 'Sam ' WHEN 3 THEN 'Alex ' WHEN 4 THEN 'Robin ' ELSE 'Casey ' END
        + CASE @i % 7 WHEN 0 THEN 'Dunmore' WHEN 1 THEN 'Achterberg' WHEN 2 THEN 'Villanova' WHEN 3 THEN 'Okonjo' WHEN 4 THEN 'Lindqvist' WHEN 5 THEN 'Farrow' ELSE 'Bexley' END,
        '555-01' + RIGHT('0' + CONVERT(varchar(3), @i), 2), 'contact' + CONVERT(varchar(5), @i) + '@example.com', 1)
    SET @i = @i + 1
END
UPDATE CustomerContacts SET IsPrimary = 1
INSERT INTO CustomerNotes (CustomerID, NoteText, EnteredBy, EnteredDate) VALUES (1, 'Call before delivery, gate is locked until 7.', 4, '2025-03-11')
INSERT INTO CustomerNotes (CustomerID, NoteText, EnteredBy, EnteredDate) VALUES (3, 'Needs PO number on every invoice.', 2, '2025-06-02')
INSERT INTO CustomerNotes (CustomerID, NoteText, EnteredBy, EnteredDate) VALUES (12, 'Tax cert on file.', 1, '2024-11-19')
GO
-- rental history
DECLARE @seed bigint, @i int, @k int, @items int, @start datetime, @due datetime, @ret datetime, @dur int, @late int
DECLARE @cust int, @branch int, @emp int, @eq int, @qty int, @d money, @w money, @pct decimal(5,4), @amt money, @tot money
DECLARE @rid int, @iid int, @item int, @fee money, @cost money, @chg money, @dt int, @paydt datetime, @bal money, @txt varchar(150)
DECLARE @ids TABLE (id int)
SET @seed = 20060314
SET @i = 1
WHILE @i <= 1040
BEGIN
    SET @seed = (@seed * 1103515245 + 12345) % 2147483648
    SET @cust = 1 + (@seed / 65536) % 60
    SET @seed = (@seed * 1103515245 + 12345) % 2147483648
    SET @dur = 1 + (@seed / 65536) % 18
    SET @seed = (@seed * 1103515245 + 12345) % 2147483648
    SET @late = CASE (@seed / 65536) % 10 WHEN 0 THEN 1 WHEN 1 THEN 3 WHEN 2 THEN 5 ELSE 0 END
    SET @seed = (@seed * 1103515245 + 12345) % 2147483648
    SET @items = CASE (@seed / 65536) % 6 WHEN 0 THEN 3 WHEN 1 THEN 2 WHEN 2 THEN 2 ELSE 1 END
    SET @branch = CASE WHEN @i % 5 IN (0,1,2) THEN 1 WHEN @i % 5 = 3 THEN 2 ELSE 3 END
    SET @emp = CASE @branch WHEN 1 THEN 4 + @i % 2 WHEN 2 THEN 6 ELSE 7 END

    SET @start = DATEADD(day, (@i * 735) / 1040, '2024-10-01')
    SET @due = DATEADD(day, @dur, @start)
    SET @ret = DATEADD(day, @late, @due)
    IF @ret > '2026-10-15'
    BEGIN
        SET @late = 0
        SET @due = DATEADD(day, 3, @start)
        SET @ret = @due
    END

    UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), @start, 120) WHERE SettingKey = 'BusinessDate'
    DELETE FROM @ids
    SET @txt = CASE WHEN @i % 4 = 0 THEN 'PO' + CONVERT(varchar(10), 40000 + @i * 7) ELSE NULL END
    INSERT INTO @ids EXEC usp_Rental_Insert @cust, @branch, @emp, @start, @due, @txt, NULL, 0
    SELECT @rid = id FROM @ids

    SET @seed = (@seed * 1103515245 + 12345) % 2147483648
    SET @k = 0
    WHILE @k < @items
    BEGIN
        SET @eq = 1 + ((@seed / 65536) + @k * 7) % 24
        SET @qty = CASE WHEN (@i + @k) % 9 = 0 THEN 2 ELSE 1 END
        SELECT @d = DailyRate, @w = WeeklyRate FROM Equipment WHERE EquipmentID = @eq
        EXEC usp_RentalItem_Insert @rid, @eq, @qty, @d, @w, 0
        SET @k = @k + 1
    END
    EXEC usp_Rental_CalcAmount @rid

    IF @i % 97 = 0
        EXEC usp_Rental_Cancel @rid
    ELSE
    BEGIN
        UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), @ret, 120) WHERE SettingKey = 'BusinessDate'
        DECLARE it CURSOR LOCAL FAST_FORWARD FOR
            SELECT i.RentalItemID, i.Qty, i.DailyRate, c.LateFeePct FROM RentalItems i
            INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
            WHERE i.RentalID = @rid ORDER BY i.RentalItemID
        OPEN it
        FETCH NEXT FROM it INTO @item, @qty, @d, @pct
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @fee = 0
            IF @late > 1 SET @fee = ROUND((@late - 1) * @d * @pct * @qty, 2)
            EXEC usp_Return_Item @item, @qty, @fee
            FETCH NEXT FROM it INTO @item, @qty, @d, @pct
        END
        CLOSE it
        DEALLOCATE it
        EXEC usp_Return_Complete @rid, @ret

        IF @i % 13 = 0
        BEGIN
            SET @dt = 1 + (@i / 13) % 6
            SELECT @cost = DefaultCost FROM DamageTypes WHERE DamageTypeID = @dt
            SELECT @item = MIN(RentalItemID) FROM RentalItems WHERE RentalID = @rid
            SET @chg = ROUND(@cost * 1.15, 2)
            EXEC usp_Damage_Insert @rid, @item, @dt, @cost, @chg, NULL, @emp
        END

        IF @i <= 1035
        BEGIN
            UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), DATEADD(day, 1, @ret), 120) WHERE SettingKey = 'BusinessDate'
            DELETE FROM @ids
            INSERT INTO @ids EXEC usp_Invoice_Create @rid, @emp
            SELECT @iid = id FROM @ids

            DECLARE ln CURSOR LOCAL FAST_FORWARD FOR
                SELECT e.Descr, i.Qty, i.LineAmt FROM RentalItems i INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
                WHERE i.RentalID = @rid ORDER BY i.RentalItemID
            OPEN ln
            FETCH NEXT FROM ln INTO @txt, @qty, @amt
            WHILE @@FETCH_STATUS = 0
            BEGIN
                EXEC usp_InvoiceLine_Insert @iid, 'R', @txt, @qty, @amt
                FETCH NEXT FROM ln INTO @txt, @qty, @amt
            END
            CLOSE ln
            DEALLOCATE ln
            SELECT @fee = LateFee, @chg = DamageTotal FROM Rentals WHERE RentalID = @rid
            IF @fee > 0 EXEC usp_InvoiceLine_Insert @iid, 'L', 'Late fee', 1, @fee
            IF @chg > 0 EXEC usp_InvoiceLine_Insert @iid, 'D', 'Damage charges', 1, @chg
            EXEC usp_Invoice_CalcTotals @iid

            SET @seed = (@seed * 1103515245 + 12345) % 2147483648
            SET @paydt = DATEADD(day, 5 + (@seed / 65536) % 40, @ret)
            SELECT @bal = TotalAmt FROM Invoices WHERE InvoiceID = @iid
            IF @paydt <= '2026-10-18' AND NOT (@i > 850 AND @i % 23 = 0)
            BEGIN
                UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), @paydt, 120) WHERE SettingKey = 'BusinessDate'
                IF @i > 850 AND @i % 37 = 0 SET @bal = ROUND(@bal / 2, 2)
                SET @txt = CONVERT(varchar(10), 7000 + @i)
                IF @i % 111 = 0
                BEGIN
                    EXEC usp_CreditMemo_Insert @iid, 25.00, 'Late delivery', 2
                    SET @bal = @bal - 25.00
                END
                IF @i % 3 = 0 EXEC usp_Payment_Insert @iid, @bal, 'Card', NULL, @emp
                ELSE EXEC usp_Payment_Insert @iid, @bal, 'Check', @txt, @emp
            END
        END
    END
    SET @i = @i + 1
END
GO
-- currently out
DECLARE @o TABLE (n int, cust int, branch int, emp int, eq int, qty int, eq2 int, st datetime, due datetime, po varchar(30))
INSERT INTO @o VALUES
( 1,  1, 1, 4,  1, 1, NULL, '2026-10-07', '2026-10-14', NULL),
( 2,  2, 2, 6,  5, 1, NULL, '2026-10-08', '2026-10-15', 'LB-2281'),
( 3,  3, 1, 5,  9, 1, NULL, '2026-10-12', '2026-10-15', 'AP-0914'),
( 4,  4, 1, 4, 12, 1, NULL, '2026-10-14', '2026-10-17', NULL),
( 5,  5, 3, 7, 15, 1, NULL, '2026-10-14', '2026-10-18', NULL),
( 6, 14, 1, 4,  7, 1, NULL, '2026-10-13', '2026-10-20', NULL),
( 7, 22, 2, 6, 23, 2, NULL, '2026-10-13', '2026-10-21', 'PO77120'),
( 8, 31, 1, 5, 17, 1, 18,   '2026-10-14', '2026-10-21', NULL),
( 9,  9, 3, 7,  3, 1, NULL, '2026-10-15', '2026-10-22', NULL),
(10, 40, 1, 4,  6, 1, 9,    '2026-10-15', '2026-10-23', NULL),
(11, 17, 2, 6, 14, 1, NULL, '2026-10-16', '2026-10-23', NULL),
(12, 28, 1, 5, 20, 2, NULL, '2026-10-16', '2026-10-26', NULL),
(13, 55, 3, 7,  8, 1, NULL, '2026-10-16', '2026-10-29', NULL),
(14, 36, 1, 4, 13, 1, 24,   '2026-10-17', '2026-10-31', 'SB-19'),
(15, 48, 1, 4,  2, 1, NULL, '2026-10-19', '2026-11-02', NULL)
DECLARE @n int, @cust int, @branch int, @emp int, @eq int, @qty int, @eq2 int, @st datetime, @due datetime, @po varchar(30), @rid int, @d money, @w money
DECLARE @ids TABLE (id int)
SET @n = 1
WHILE @n <= 15
BEGIN
    SELECT @cust = cust, @branch = branch, @emp = emp, @eq = eq, @qty = qty, @eq2 = eq2, @st = st, @due = due, @po = po FROM @o WHERE n = @n
    UPDATE AppSettings SET SettingValue = CONVERT(varchar(10), @st, 120) WHERE SettingKey = 'BusinessDate'
    DELETE FROM @ids
    INSERT INTO @ids EXEC usp_Rental_Insert @cust, @branch, @emp, @st, @due, @po, NULL, 0
    SELECT @rid = id FROM @ids
    SELECT @d = DailyRate, @w = WeeklyRate FROM Equipment WHERE EquipmentID = @eq
    EXEC usp_RentalItem_Insert @rid, @eq, @qty, @d, @w, 0
    IF @eq2 IS NOT NULL
    BEGIN
        SELECT @d = DailyRate, @w = WeeklyRate FROM Equipment WHERE EquipmentID = @eq2
        EXEC usp_RentalItem_Insert @rid, @eq2, 1, @d, @w, 0
    END
    EXEC usp_Rental_CalcAmount @rid
    SET @n = @n + 1
END
GO
-- shop
UPDATE AppSettings SET SettingValue = '2026-08-03' WHERE SettingKey = 'BusinessDate'
EXEC usp_Maint_Open 5, 1, 1, 'Replace boom cylinder seal'
EXEC usp_Maint_Open 12, 2, 1, 'Will not hold load'
UPDATE AppSettings SET SettingValue = '2026-08-12' WHERE SettingKey = 'BusinessDate'
EXEC usp_Maint_Close 1, 612.40
EXEC usp_Maint_Close 2, 185.00
UPDATE AppSettings SET SettingValue = '2026-10-12' WHERE SettingKey = 'BusinessDate'
EXEC usp_Maint_Open 1, 1, 1, 'Annual inspection'
EXEC usp_Maint_Open 21, 3, 2, 'Impeller worn'
UPDATE AppSettings SET SettingValue = '2026-10-19' WHERE SettingKey = 'BusinessDate'
GO
PRINT 'Seed complete'
GO
