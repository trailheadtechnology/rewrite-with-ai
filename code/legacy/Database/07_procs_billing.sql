USE RentalTrack
GO
CREATE PROCEDURE usp_Invoice_GetList
    @StatusCd char(1) = NULL, @Search varchar(50) = NULL
AS
SET NOCOUNT ON
SELECT TOP 200 i.InvoiceID, i.InvoiceNo, i.InvoiceDate, i.DueDate, c.CustName, r.RentalNo, i.TotalAmt, i.AmtPaid,
       i.TotalAmt - i.AmtPaid AS Balance, i.StatusCd
FROM Invoices i
INNER JOIN Customers c ON c.CustomerID = i.CustomerID
INNER JOIN Rentals r ON r.RentalID = i.RentalID
WHERE (@StatusCd IS NULL OR i.StatusCd = @StatusCd)
  AND (@Search IS NULL OR c.CustName LIKE '%' + @Search + '%' OR i.InvoiceNo LIKE @Search + '%')
ORDER BY i.InvoiceID DESC
GO
CREATE PROCEDURE usp_Invoice_Get
    @InvoiceID int
AS
SET NOCOUNT ON
SELECT i.*, c.CustNo, c.CustName, c.TaxExempt, c.DiscountPct, r.RentalNo, r.StartDate, r.ReturnDate, r.PONumber
FROM Invoices i
INNER JOIN Customers c ON c.CustomerID = i.CustomerID
INNER JOIN Rentals r ON r.RentalID = i.RentalID
WHERE i.InvoiceID = @InvoiceID
GO
CREATE PROCEDURE usp_Invoice_GetBillTo
    @InvoiceID int
AS
SELECT c.CustName, c.Addr1, c.City, c.State, c.Zip, b.BranchName, b.Address1 AS BranchAddr, b.City AS BranchCity, b.State AS BranchState, b.Phone AS BranchPhone
FROM Invoices i INNER JOIN Customers c ON c.CustomerID = i.CustomerID
INNER JOIN Rentals r ON r.RentalID = i.RentalID INNER JOIN Branches b ON b.BranchID = r.BranchID
WHERE i.InvoiceID = @InvoiceID
GO
CREATE PROCEDURE usp_Rental_ReadyToInvoice
AS
SET NOCOUNT ON
SELECT r.RentalID, r.RentalNo, c.CustName, r.ReturnDate, r.RentalAmt, r.LateFee, r.DamageTotal
FROM Rentals r INNER JOIN Customers c ON c.CustomerID = r.CustomerID
WHERE r.StatusCd = 'R' ORDER BY r.ReturnDate, r.RentalID
GO
CREATE PROCEDURE usp_Invoice_GetTaxRate
    @RentalID int
AS
SET NOCOUNT ON
SELECT TOP 1 CASE WHEN c.TaxExempt = 1 THEN 0 ELSE t.RatePct END AS RatePct
FROM Rentals r
INNER JOIN Customers c ON c.CustomerID = r.CustomerID
INNER JOIN Branches b ON b.BranchID = r.BranchID
INNER JOIN TaxRates t ON t.StateCd = b.State AND t.EffDate <= dbo.fnBizDate()
WHERE r.RentalID = @RentalID
ORDER BY t.EffDate DESC
GO
CREATE PROCEDURE usp_Invoice_Create
    @RentalID int, @EmpID int
AS
SET NOCOUNT ON
DECLARE @n int, @terms int, @id int
SELECT @terms = CONVERT(int, SettingValue) FROM AppSettings WHERE SettingKey = 'TermsDays'
EXEC GetNextNumber 'INVOICE', @n OUTPUT
INSERT INTO Invoices (InvoiceNo, RentalID, CustomerID, InvoiceDate, DueDate, StatusCd, EmpID)
SELECT 'INV-' + CONVERT(varchar(6), @n), RentalID, CustomerID, dbo.fnBizDate(), DATEADD(day, @terms, dbo.fnBizDate()), 'O', @EmpID
FROM Rentals WHERE RentalID = @RentalID
SET @id = @@IDENTITY
EXEC usp_Rental_SetStatus @RentalID, 'I'
SELECT @id AS InvoiceID
GO
CREATE PROCEDURE usp_InvoiceLine_Insert
    @InvoiceID int, @LineType char(1), @Descr varchar(150), @Qty int, @Amt money
AS
SET NOCOUNT ON
DECLARE @ln int
SELECT @ln = ISNULL(MAX(LineNum), 0) + 1 FROM InvoiceLines WHERE InvoiceID = @InvoiceID
INSERT INTO InvoiceLines (InvoiceID, LineNum, LineType, Descr, Qty, Amt) VALUES (@InvoiceID, @ln, @LineType, @Descr, @Qty, @Amt)
GO
CREATE PROCEDURE usp_InvoiceLines_Get
    @InvoiceID int
AS
SELECT LineNum, LineType, Descr, Qty, Amt FROM InvoiceLines WHERE InvoiceID = @InvoiceID ORDER BY LineNum
GO
CREATE PROCEDURE usp_Invoice_CalcTotals
    @InvoiceID int
AS
SET NOCOUNT ON
DECLARE @rent money, @late money, @dmg money, @disc money, @tax money, @pct decimal(5,2), @rate decimal(6,4), @exempt bit, @st char(2), @dt datetime

SELECT @rent = ISNULL(SUM(CASE WHEN LineType = 'R' THEN Amt ELSE 0 END), 0),
       @late = ISNULL(SUM(CASE WHEN LineType = 'L' THEN Amt ELSE 0 END), 0),
       @dmg  = ISNULL(SUM(CASE WHEN LineType = 'D' THEN Amt ELSE 0 END), 0)
FROM InvoiceLines WHERE InvoiceID = @InvoiceID

SELECT @pct = c.DiscountPct, @exempt = c.TaxExempt, @st = b.State, @dt = i.InvoiceDate
FROM Invoices i INNER JOIN Customers c ON c.CustomerID = i.CustomerID
INNER JOIN Rentals r ON r.RentalID = i.RentalID
INNER JOIN Branches b ON b.BranchID = r.BranchID
WHERE i.InvoiceID = @InvoiceID

SELECT TOP 1 @rate = RatePct FROM TaxRates WHERE StateCd = @st AND EffDate <= @dt ORDER BY EffDate DESC
IF @exempt = 1 SET @rate = 0

SET @disc = ROUND(@rent * @pct / 100, 2)
SET @tax = ROUND((@rent - @disc + @late) * ISNULL(@rate, 0), 2)

UPDATE Invoices SET RentalAmt = @rent, LateFeeAmt = @late, DamageAmt = @dmg, DiscountAmt = @disc, TaxAmt = @tax,
    TotalAmt = @rent + @late + @dmg - @disc + @tax
WHERE InvoiceID = @InvoiceID
GO
CREATE PROCEDURE usp_Invoice_GetByRental
    @RentalID int
AS
SELECT InvoiceID, InvoiceNo, StatusCd, TotalAmt FROM Invoices WHERE RentalID = @RentalID AND StatusCd <> 'V'
GO
CREATE PROCEDURE usp_Invoice_Void
    @InvoiceID int
AS
SET NOCOUNT ON
DECLARE @r int
IF EXISTS (SELECT * FROM Invoices WHERE InvoiceID = @InvoiceID AND (AmtPaid > 0 OR StatusCd = 'V'))
BEGIN
    SELECT 0 AS Ok
    RETURN
END
SELECT @r = RentalID FROM Invoices WHERE InvoiceID = @InvoiceID
UPDATE Invoices SET StatusCd = 'V' WHERE InvoiceID = @InvoiceID
EXEC usp_Rental_SetStatus @r, 'R'
SELECT 1 AS Ok
GO
CREATE PROCEDURE usp_Invoice_UpdateDueDate
    @InvoiceID int, @DueDate datetime
AS
UPDATE Invoices SET DueDate = @DueDate WHERE InvoiceID = @InvoiceID
GO
CREATE PROCEDURE usp_Invoice_MarkPrinted
    @InvoiceID int
AS
UPDATE Invoices SET PrintedDate = dbo.fnBizDate() WHERE InvoiceID = @InvoiceID AND PrintedDate IS NULL
GO
CREATE PROCEDURE usp_Invoice_OpenByCustomer
    @CustomerID int
AS
SELECT InvoiceID, InvoiceNo, InvoiceDate, DueDate, TotalAmt, AmtPaid, TotalAmt - AmtPaid AS Balance
FROM Invoices WHERE CustomerID = @CustomerID AND StatusCd = 'O' ORDER BY DueDate, InvoiceID
GO
CREATE PROCEDURE usp_Invoice_RecalcPaid
    @InvoiceID int
AS
SET NOCOUNT ON
DECLARE @p money
SELECT @p = ISNULL((SELECT SUM(Amt) FROM Payments WHERE InvoiceID = @InvoiceID), 0)
          + ISNULL((SELECT SUM(Amt) FROM CreditMemos WHERE InvoiceID = @InvoiceID), 0)
UPDATE Invoices SET AmtPaid = @p, StatusCd = CASE WHEN @p >= TotalAmt THEN 'P' ELSE 'O' END
WHERE InvoiceID = @InvoiceID AND StatusCd <> 'V'
GO
CREATE PROCEDURE usp_Payment_Insert
    @InvoiceID int, @Amt money, @PayMethod varchar(20), @RefNo varchar(30), @EmpID int
AS
SET NOCOUNT ON
INSERT INTO Payments (InvoiceID, PayDate, Amt, PayMethod, RefNo, EmpID) VALUES (@InvoiceID, dbo.fnBizDate(), @Amt, @PayMethod, @RefNo, @EmpID)
EXEC usp_Invoice_RecalcPaid @InvoiceID
GO
CREATE PROCEDURE usp_Payment_ListByInvoice
    @InvoiceID int
AS
SELECT PaymentID, PayDate, Amt, PayMethod, RefNo FROM Payments WHERE InvoiceID = @InvoiceID ORDER BY PaymentID
GO
CREATE PROCEDURE usp_Payment_RecentByCustomer
    @CustomerID int
AS
SELECT TOP 10 p.PayDate, i.InvoiceID, i.InvoiceNo, p.Amt, p.PayMethod, p.RefNo
FROM Payments p INNER JOIN Invoices i ON i.InvoiceID = p.InvoiceID
WHERE i.CustomerID = @CustomerID ORDER BY p.PayDate DESC, p.PaymentID DESC
GO
CREATE PROCEDURE usp_Payment_Delete
    @PaymentID int
AS
SET NOCOUNT ON
DECLARE @i int
SELECT @i = InvoiceID FROM Payments WHERE PaymentID = @PaymentID
DELETE FROM Payments WHERE PaymentID = @PaymentID
EXEC usp_Invoice_RecalcPaid @i
GO
CREATE PROCEDURE usp_CreditMemo_Insert
    @InvoiceID int, @Amt money, @Reason varchar(200), @EmpID int
AS
SET NOCOUNT ON
DECLARE @n int
EXEC GetNextNumber 'CREDITMEMO', @n OUTPUT
INSERT INTO CreditMemos (CMNo, InvoiceID, CustomerID, CMDate, Amt, Reason, EmpID)
SELECT 'CM-' + CONVERT(varchar(6), @n), InvoiceID, CustomerID, dbo.fnBizDate(), @Amt, @Reason, @EmpID
FROM Invoices WHERE InvoiceID = @InvoiceID
EXEC usp_Invoice_RecalcPaid @InvoiceID
GO
CREATE PROCEDURE usp_CreditMemo_ListByInvoice
    @InvoiceID int
AS
SELECT CMNo, CMDate, Amt, Reason FROM CreditMemos WHERE InvoiceID = @InvoiceID ORDER BY CreditMemoID
GO
CREATE PROCEDURE usp_Cust_Statement
    @CustomerID int, @FromDate datetime, @ToDate datetime
AS
SET NOCOUNT ON
SELECT InvoiceDate AS TranDate, 1 AS Seq, 'Invoice' AS TranType, InvoiceNo AS RefNo, TotalAmt AS Amt
FROM Invoices WHERE CustomerID = @CustomerID AND StatusCd <> 'V' AND InvoiceDate BETWEEN @FromDate AND @ToDate
UNION ALL
SELECT p.PayDate, 2, 'Payment', i.InvoiceNo, 0 - p.Amt
FROM Payments p INNER JOIN Invoices i ON i.InvoiceID = p.InvoiceID
WHERE i.CustomerID = @CustomerID AND p.PayDate BETWEEN @FromDate AND @ToDate
UNION ALL
SELECT CMDate, 3, 'Credit', CMNo, 0 - Amt
FROM CreditMemos WHERE CustomerID = @CustomerID AND CMDate BETWEEN @FromDate AND @ToDate
ORDER BY 1, 2, 4

SELECT ISNULL((SELECT SUM(TotalAmt) FROM Invoices WHERE CustomerID = @CustomerID AND StatusCd <> 'V' AND InvoiceDate < @FromDate), 0)
     - ISNULL((SELECT SUM(p.Amt) FROM Payments p INNER JOIN Invoices i ON i.InvoiceID = p.InvoiceID WHERE i.CustomerID = @CustomerID AND p.PayDate < @FromDate), 0)
     - ISNULL((SELECT SUM(Amt) FROM CreditMemos WHERE CustomerID = @CustomerID AND CMDate < @FromDate), 0) AS OpeningBal
GO
