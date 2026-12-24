USE RentalTrack
GO
CREATE PROCEDURE GetNextNumber
    @NumType varchar(20),
    @Num int OUTPUT
AS
SET NOCOUNT ON
UPDATE NextNumbers SET @Num = NextVal, NextVal = NextVal + 1 WHERE NumType = @NumType
GO
CREATE PROCEDURE usp_Rental_GetList
    @StatusCd char(1) = NULL,
    @BranchID int = NULL,
    @Search varchar(50) = NULL
AS
SET NOCOUNT ON
SELECT r.RentalID, r.RentalNo, c.CustName, r.StartDate, r.DueDate, r.ReturnDate, r.StatusCd, s.StatusDesc,
    (SELECT TOP 1 e.Descr FROM RentalItems i INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
      WHERE i.RentalID = r.RentalID ORDER BY i.RentalItemID) AS EquipDescr,
    (SELECT COUNT(*) FROM RentalItems i WHERE i.RentalID = r.RentalID) AS ItemCount
FROM Rentals r
INNER JOIN Customers c ON c.CustomerID = r.CustomerID
INNER JOIN RentalStatus s ON s.StatusCd = r.StatusCd
WHERE (@StatusCd IS NULL OR r.StatusCd = @StatusCd)
  AND (@BranchID IS NULL OR r.BranchID = @BranchID)
  AND (@Search IS NULL OR c.CustName LIKE '%' + @Search + '%' OR r.RentalNo LIKE @Search + '%')
ORDER BY CASE WHEN r.StatusCd = 'O' THEN 0 ELSE 1 END,
         CASE WHEN r.StatusCd = 'O' THEN r.DueDate END,
         CASE WHEN r.StatusCd <> 'O' THEN r.RentalID END DESC,
         r.RentalNo
GO
CREATE PROCEDURE usp_Rental_Get
    @RentalID int
AS
SET NOCOUNT ON
SELECT r.*, c.CustNo, c.CustName, c.Phone, c.TaxExempt, c.DiscountPct, c.StatusCd AS CustStatus,
       b.BranchName, s.StatusDesc, e.FirstName + ' ' + e.LastName AS EmpName
FROM Rentals r
INNER JOIN Customers c ON c.CustomerID = r.CustomerID
INNER JOIN Branches b ON b.BranchID = r.BranchID
INNER JOIN RentalStatus s ON s.StatusCd = r.StatusCd
LEFT JOIN Employees e ON e.EmpID = r.EmpID
WHERE r.RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_GetByNo
    @RentalNo varchar(10)
AS
SET NOCOUNT ON
SELECT RentalID, RentalNo, StatusCd FROM Rentals WHERE RentalNo = @RentalNo
GO
CREATE PROCEDURE sp_RentalSearch
    @txt varchar(50)
AS
SELECT TOP 25 r.RentalID, r.RentalNo, c.CustName, r.DueDate, r.StatusCd
FROM Rentals r, Customers c
WHERE c.CustomerID = r.CustomerID
AND (c.CustName LIKE '%' + @txt + '%' OR r.PONumber = @txt)
ORDER BY r.RentalID DESC
GO
CREATE PROCEDURE usp_Rental_DueToday
    @BranchID int
AS
SET NOCOUNT ON
SELECT r.RentalID, r.RentalNo, c.CustName, c.Phone, r.DueDate,
       DATEDIFF(day, r.DueDate, dbo.fnBizDate()) AS DaysLate
FROM Rentals r
INNER JOIN Customers c ON c.CustomerID = r.CustomerID
WHERE r.StatusCd = 'O' AND r.DueDate <= DATEADD(day, 1, dbo.fnBizDate())
  AND (@BranchID = 0 OR r.BranchID = @BranchID)
ORDER BY r.DueDate, r.RentalNo
GO
CREATE PROCEDURE usp_Rental_Insert
    @CustomerID int, @BranchID int, @EmpID int,
    @StartDate datetime, @DueDate datetime,
    @PONumber varchar(30) = NULL, @Notes varchar(500) = NULL,
    @RentalAmt money
AS
SET NOCOUNT ON
DECLARE @n int, @id int
EXEC GetNextNumber 'RENTAL', @n OUTPUT
INSERT INTO Rentals (RentalNo, CustomerID, BranchID, EmpID, StartDate, DueDate, StatusCd, PONumber, Notes, RentalAmt, CreatedDate)
VALUES ('R-' + CONVERT(varchar(8), @n), @CustomerID, @BranchID, @EmpID, @StartDate, @DueDate, 'O', @PONumber, @Notes, @RentalAmt, dbo.fnBizDate())
SET @id = SCOPE_IDENTITY()
SELECT @id AS RentalID
GO
CREATE PROCEDURE usp_RentalItem_Insert
    @RentalID int, @EquipmentID int, @Qty int,
    @DailyRate money, @WeeklyRate money, @LineAmt money
AS
SET NOCOUNT ON
INSERT INTO RentalItems (RentalID, EquipmentID, Qty, DailyRate, WeeklyRate, LineAmt)
VALUES (@RentalID, @EquipmentID, @Qty, @DailyRate, @WeeklyRate, @LineAmt)
GO
CREATE PROCEDURE usp_RentalItems_Get
    @RentalID int
AS
SET NOCOUNT ON
SELECT i.*, e.EquipCode, e.Descr, e.ReplacementValue, c.LateFeePct
FROM RentalItems i
INNER JOIN Equipment e ON e.EquipmentID = i.EquipmentID
INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
WHERE i.RentalID = @RentalID
ORDER BY i.RentalItemID
GO
CREATE PROCEDURE sp_GetEquipRates
    @EquipID int
AS
SELECT EquipmentID, EquipCode, Descr, DailyRate, WeeklyRate FROM Equipment WHERE EquipmentID = @EquipID
GO
CREATE PROCEDURE usp_CheckAvailability
    @EquipmentID int, @BranchID int
AS
SET NOCOUNT ON
SELECT ISNULL(SUM(QtyOnHand), 0) AS Avail
FROM InventoryStock WITH (NOLOCK)
WHERE EquipmentID = @EquipmentID AND BranchID = @BranchID
GO
CREATE PROCEDURE usp_Rental_CheckCredit
    @CustomerID int
AS
SET NOCOUNT ON
SELECT c.CreditLimit, c.StatusCd,
    ISNULL((SELECT SUM(TotalAmt - AmtPaid) FROM Invoices WHERE CustomerID = c.CustomerID AND StatusCd = 'O'), 0) +
    ISNULL((SELECT SUM(RentalAmt + LateFee + DamageTotal) FROM Rentals WHERE CustomerID = c.CustomerID AND StatusCd IN ('O','R')), 0) AS Exposure
FROM Customers c
WHERE c.CustomerID = @CustomerID
GO
CREATE PROCEDURE usp_Rental_CalcAmount
    @RentalID int
AS
SET NOCOUNT ON
DECLARE @days int, @wks int, @xtra int
SELECT @days = DATEDIFF(day, StartDate, DueDate) FROM Rentals WHERE RentalID = @RentalID
IF @days < 1 SET @days = 1
SET @wks = @days / 7
SET @xtra = @days % 7

IF @wks = 0
    UPDATE RentalItems
    SET LineAmt = Qty * CASE WHEN @days * DailyRate > WeeklyRate THEN WeeklyRate ELSE @days * DailyRate END
    WHERE RentalID = @RentalID
ELSE
    UPDATE RentalItems
    SET LineAmt = Qty * ((@wks * WeeklyRate) + (@xtra * DailyRate))
    WHERE RentalID = @RentalID

UPDATE Rentals SET RentalAmt = (SELECT SUM(LineAmt) FROM RentalItems WHERE RentalID = @RentalID)
WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_Extend
    @RentalID int, @NewDueDate datetime, @EmpID int, @Reason varchar(200) = NULL
AS
SET NOCOUNT ON
DECLARE @old datetime
SELECT @old = DueDate FROM Rentals WHERE RentalID = @RentalID
INSERT INTO RentalExtensions (RentalID, OldDueDate, NewDueDate, ExtDate, EmpID, Reason)
VALUES (@RentalID, @old, @NewDueDate, dbo.fnBizDate(), @EmpID, @Reason)
UPDATE Rentals SET DueDate = @NewDueDate WHERE RentalID = @RentalID
EXEC usp_Rental_CalcAmount @RentalID
GO
CREATE PROCEDURE usp_RentalExt_GetByRental
    @RentalID int
AS
SET NOCOUNT ON
SELECT x.*, e.EmpCode FROM RentalExtensions x LEFT JOIN Employees e ON e.EmpID = x.EmpID
WHERE x.RentalID = @RentalID ORDER BY x.ExtID
GO
CREATE PROCEDURE usp_Rental_Cancel
    @RentalID int
AS
SET NOCOUNT ON
DECLARE @item int
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT RentalItemID FROM RentalItems WHERE RentalID = @RentalID
OPEN c
FETCH NEXT FROM c INTO @item
WHILE @@FETCH_STATUS = 0
BEGIN
    UPDATE RentalItems SET ReturnedQty = Qty WHERE RentalItemID = @item
    FETCH NEXT FROM c INTO @item
END
CLOSE c
DEALLOCATE c
UPDATE Rentals SET StatusCd = 'C', RentalAmt = 0 WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_UpdateNotes
    @RentalID int, @Notes varchar(500)
AS
UPDATE Rentals SET Notes = @Notes WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_UpdatePO
    @RentalID int, @PONumber varchar(30)
AS
UPDATE Rentals SET PONumber = @PONumber WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_SetStatus
    @RentalID int, @StatusCd char(1)
AS
UPDATE Rentals SET StatusCd = @StatusCd WHERE RentalID = @RentalID
GO
CREATE PROCEDURE usp_Rental_HistoryByCustomer
    @CustomerID int
AS
SET NOCOUNT ON
SELECT TOP 20 r.RentalID, r.RentalNo, r.StartDate, r.DueDate, r.ReturnDate, s.StatusDesc, r.RentalAmt, r.LateFee, r.DamageTotal
FROM Rentals r INNER JOIN RentalStatus s ON s.StatusCd = r.StatusCd
WHERE r.CustomerID = @CustomerID
ORDER BY r.RentalID DESC
GO
